using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Domain.Entities;
using WorldSportPartners.Domain.Enums;
using WorldSportPartners.Infrastructure.Persistence;
using WorldSportPartners.Api.Services;
using WorldSportPartners.Infrastructure.Services;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class PartnersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly HomeSnapshotCache _homeCache;

    public PartnersController(AppDbContext db, HomeSnapshotCache homeCache)
    {
        _db = db;
        _homeCache = homeCache;
    }

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    private async Task<UserProfile?> MyProfile(CancellationToken ct)
    {
        var uid = UserId;
        if (uid is null) return null;
        return await _db.UserProfiles.FirstOrDefaultAsync(p => p.IdentityUserId == uid, ct);
    }

    /// <summary>
    /// Search partners by sport / location / level with optional soft date window.
    /// Location is the primary hard filter when set. Date is soft: prefer overlapping
    /// availability, keep nearby players when the window is sparse, never dump distant noise.
    /// </summary>
    [HttpGet("search")]
    public async Task<ActionResult<object>> Search(
        [FromQuery] Guid sportId,
        [FromQuery] Guid? locationId,
        [FromQuery] string? level,
        [FromQuery] DateOnly? date,
        [FromQuery] DateOnly? dateFrom,
        [FromQuery] DateOnly? dateTo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken ct = default)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });
        (page, pageSize) = Paging.Normalize(page, pageSize);

        // Soft window: dateFrom/dateTo preferred; legacy single `date` still works.
        DateOnly? windowFrom = dateFrom ?? date;
        DateOnly? windowTo = dateTo ?? date;
        if (windowFrom.HasValue && windowTo.HasValue && windowTo < windowFrom)
            (windowFrom, windowTo) = (windowTo, windowFrom);
        var dateMatters = windowFrom.HasValue && windowTo.HasValue;

        List<Guid>? locationIds = null;
        Guid? selectedCountryId = null;
        if (locationId.HasValue)
        {
            locationIds = await ExpandLocationTree(locationId.Value, ct);
            selectedCountryId = await ResolveCountryId(locationId.Value, ct);
        }

        // Profiles with availability overlapping the soft window (optionally at location).
        HashSet<Guid> dateMatchIds = new();
        if (dateMatters)
        {
            var availQ = _db.UserLocationAvailabilities.AsNoTracking()
                .Where(a => a.FromDate <= windowTo!.Value && a.ToDate >= windowFrom!.Value);
            if (locationIds is not null)
                availQ = availQ.Where(a => locationIds.Contains(a.LocationId));
            dateMatchIds = (await availQ.Select(a => a.UserProfileId).Distinct().ToListAsync(ct)).ToHashSet();
        }

        HashSet<Guid>? locationPresenceIds = null;
        if (locationIds is not null)
        {
            locationPresenceIds = (await _db.UserLocationAvailabilities.AsNoTracking()
                .Where(a => locationIds.Contains(a.LocationId))
                .Select(a => a.UserProfileId)
                .Distinct()
                .ToListAsync(ct)).ToHashSet();
        }

        var q = _db.SportProfiles.AsNoTracking()
            .Include(sp => sp.UserProfile)!.ThenInclude(u => u!.Location)
            .Include(sp => sp.Sport)
            .Where(sp => sp.SportId == sportId
                && sp.UserProfileId != me.Id
                && sp.UserProfile!.IsActive
                && !sp.UserProfile.IsAdmin);

        if (!string.IsNullOrWhiteSpace(level))
            q = q.Where(sp => sp.Level == level);

        // Location-first hard scope: home location in tree OR availability at location.
        if (locationIds is not null)
        {
            var presence = locationPresenceIds ?? new HashSet<Guid>();
            q = q.Where(sp =>
                (sp.UserProfile!.LocationId != null && locationIds.Contains(sp.UserProfile.LocationId.Value))
                || presence.Contains(sp.UserProfileId));
        }

        var candidates = await q.Select(sp => new
        {
            ProfileId = sp.UserProfileId,
            sp.UserProfile!.DisplayName,
            LocationId = sp.UserProfile.LocationId,
            Location = sp.UserProfile.Location == null ? null : new
            {
                sp.UserProfile.Location.Id,
                sp.UserProfile.Location.ParentId,
                sp.UserProfile.Location.NameEn,
                sp.UserProfile.Location.NameTr,
                sp.UserProfile.Location.Code,
                sp.UserProfile.Location.Level
            },
            PreferredVenue = sp.UserProfile.PreferredVenue,
            AboutText = sp.UserProfile.AboutText,
            IsCoach = sp.UserProfile.IsCoach,
            IsAthlete = sp.UserProfile.IsAthlete,
            CoachStartYear = sp.UserProfile.CoachStartYear,
            AthleteStartYear = sp.UserProfile.AthleteStartYear,
            CoachHourlyRate = sp.UserProfile.CoachHourlyRate,
            CoachHourlyCurrency = sp.UserProfile.CoachHourlyCurrency,
            SportId = sp.SportId,
            SportName = sp.Sport!.Name,
            sp.Level,
            sp.Club,
            sp.Availability,
            Ratings = new
            {
                sp.UserProfile.OverallRating,
                sp.UserProfile.RatingCount,
                sp.UserProfile.AvgReliability,
                sp.UserProfile.AvgSkillMatch,
                sp.UserProfile.AvgSportsmanship,
                sp.UserProfile.AvgCommunication
            }
        }).ToListAsync(ct);

        var dateMatchCount = candidates.Count(c => dateMatchIds.Contains(c.ProfileId));
        // Soft empty window: keep location cohort instead of zeroing out.
        var relaxedDate = dateMatters && dateMatchCount == 0 && locationIds is not null;

        var presenceSet = locationPresenceIds ?? new HashSet<Guid>();
        var ranked = candidates
            .Select(c =>
            {
                var inTree = locationIds is not null
                    && c.LocationId.HasValue
                    && locationIds.Contains(c.LocationId.Value);
                var hasPresence = presenceSet.Contains(c.ProfileId);
                var sameCountry = false;
                if (selectedCountryId.HasValue && c.Location is not null)
                {
                    sameCountry = c.Location.Level == 0
                        ? c.Location.Id == selectedCountryId.Value
                        : c.Location.ParentId == selectedCountryId.Value
                          || c.Location.Id == selectedCountryId.Value;
                }

                var dateHit = dateMatters && dateMatchIds.Contains(c.ProfileId);
                // Lower is better: date+local → local → same country → distant.
                var rank = dateHit && (inTree || hasPresence) ? 0
                    : (inTree || hasPresence) ? (dateMatters ? 1 : 0)
                    : sameCountry ? 2
                    : 3;

                return new { Row = c, Rank = rank, DateHit = dateHit };
            })
            // Location-first: drop distant noise when a place is selected.
            .Where(x => locationIds is null || x.Rank <= 1)
            // One row per user (keep best rank / date hit / rating).
            .GroupBy(x => x.Row.ProfileId)
            .Select(g => g
                .OrderBy(x => x.Rank)
                .ThenByDescending(x => x.DateHit)
                .ThenByDescending(x => x.Row.Ratings.OverallRating)
                .ThenByDescending(x => x.Row.Ratings.RatingCount)
                .First())
            .OrderBy(x => x.Rank)
            .ThenByDescending(x => x.DateHit)
            .ThenByDescending(x => x.Row.Ratings.OverallRating)
            .ThenByDescending(x => x.Row.Ratings.RatingCount)
            .ToList();

        var total = ranked.Count;
        var pageRows = ranked.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        var profileIds = pageRows.Select(r => r.Row.ProfileId).ToList();

        var pending = await _db.PartnerRequests.AsNoTracking()
            .Where(r =>
                r.FromUserProfileId == me.Id &&
                r.SportId == sportId &&
                r.Status == PartnerRequestStatus.Pending &&
                profileIds.Contains(r.ToUserProfileId))
            .Select(r => new { r.Id, r.ToUserProfileId, r.CreatedAt })
            .ToListAsync(ct);
        // One pending marker per target (latest wins if legacy duplicates exist).
        var pendingByTarget = pending
            .GroupBy(x => x.ToUserProfileId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.CreatedAt).First().Id);

        // Availability windows for chips (look ahead from window start or today).
        var chipFrom = windowFrom ?? DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var chipTo = windowTo ?? chipFrom.AddDays(14);
        if (chipTo < chipFrom.AddDays(14))
            chipTo = chipFrom.AddDays(14);

        var availRows = profileIds.Count == 0
            ? new List<UserLocationAvailability>()
            : await _db.UserLocationAvailabilities.AsNoTracking()
                .Include(a => a.Location)
                .Where(a => profileIds.Contains(a.UserProfileId)
                    && a.FromDate <= chipTo
                    && a.ToDate >= chipFrom)
                .OrderBy(a => a.FromDate)
                .ToListAsync(ct);
        var availByProfile = availRows
            .GroupBy(a => a.UserProfileId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var results = pageRows.Select(x =>
        {
            var r = x.Row;
            availByProfile.TryGetValue(r.ProfileId, out var windows);
            windows ??= new List<UserLocationAvailability>();
            var days = ExpandAvailabilityDays(windows, chipFrom, chipTo, maxDays: 10);
            return new
            {
                r.ProfileId,
                r.DisplayName,
                Location = r.Location is null ? null : new
                {
                    r.Location.Id,
                    r.Location.NameEn,
                    r.Location.NameTr,
                    r.Location.Code,
                    r.Location.Level
                },
                r.PreferredVenue,
                r.AboutText,
                Roles = new
                {
                    r.IsCoach,
                    r.IsAthlete,
                    r.CoachStartYear,
                    r.AthleteStartYear,
                    r.CoachHourlyRate,
                    r.CoachHourlyCurrency
                },
                r.SportId,
                r.SportName,
                r.Level,
                r.Club,
                r.Availability,
                r.Ratings,
                MatchedDate = x.DateHit,
                AvailabilityDays = days,
                AvailabilityWindows = windows.Select(a => new
                {
                    a.FromDate,
                    a.ToDate,
                    a.VenueName,
                    Location = a.Location is null ? null : new
                    {
                        a.Location.Id,
                        a.Location.NameEn,
                        a.Location.NameTr,
                        a.Location.Code
                    }
                }),
                PendingRequestId = pendingByTarget.TryGetValue(r.ProfileId, out var reqId) ? (Guid?)reqId : null,
                RequestSent = pendingByTarget.ContainsKey(r.ProfileId)
            };
        }).ToList();

        var totalPages = pageSize <= 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);
        return Ok(new
        {
            items = results,
            total,
            page,
            pageSize,
            totalPages,
            dateMatters,
            relaxedDate,
            dateMatchCount,
            window = dateMatters ? new { from = windowFrom, to = windowTo } : null
        });
    }

    /// <summary>
    /// Dedicated coach search: coaches only, optional hourly-rate min/max and sort.
    /// </summary>
    [HttpGet("coaches")]
    public async Task<ActionResult<object>> SearchCoaches(
        [FromQuery] Guid sportId,
        [FromQuery] Guid? locationId,
        [FromQuery] string? level,
        [FromQuery] decimal? rateMin,
        [FromQuery] decimal? rateMax,
        [FromQuery] string? currency,
        [FromQuery] string? sort = "rating",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken ct = default)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });
        (page, pageSize) = Paging.Normalize(page, pageSize);

        List<Guid>? locationIds = null;
        if (locationId.HasValue)
            locationIds = await ExpandLocationTree(locationId.Value, ct);

        HashSet<Guid>? locationPresenceIds = null;
        if (locationIds is not null)
        {
            locationPresenceIds = (await _db.UserLocationAvailabilities.AsNoTracking()
                .Where(a => locationIds.Contains(a.LocationId))
                .Select(a => a.UserProfileId)
                .Distinct()
                .ToListAsync(ct)).ToHashSet();
        }

        var q = _db.SportProfiles.AsNoTracking()
            .Include(sp => sp.UserProfile)!.ThenInclude(u => u!.Location)
            .Include(sp => sp.Sport)
            .Where(sp => sp.SportId == sportId
                && sp.UserProfileId != me.Id
                && sp.UserProfile!.IsActive
                && !sp.UserProfile.IsAdmin
                && sp.UserProfile.IsCoach);

        if (!string.IsNullOrWhiteSpace(level))
            q = q.Where(sp => sp.Level == level);

        if (locationIds is not null)
        {
            var presence = locationPresenceIds ?? new HashSet<Guid>();
            q = q.Where(sp =>
                (sp.UserProfile!.LocationId != null && locationIds.Contains(sp.UserProfile.LocationId.Value))
                || presence.Contains(sp.UserProfileId));
        }

        if (rateMin.HasValue)
            q = q.Where(sp => sp.UserProfile!.CoachHourlyRate != null
                && sp.UserProfile.CoachHourlyRate >= rateMin.Value);
        if (rateMax.HasValue)
            q = q.Where(sp => sp.UserProfile!.CoachHourlyRate != null
                && sp.UserProfile.CoachHourlyRate <= rateMax.Value);
        if (!string.IsNullOrWhiteSpace(currency))
        {
            var cur = currency.Trim().ToUpperInvariant();
            q = q.Where(sp => sp.UserProfile!.CoachHourlyCurrency == cur);
        }

        var rows = await q.Select(sp => new
        {
            ProfileId = sp.UserProfileId,
            sp.UserProfile!.DisplayName,
            Location = sp.UserProfile.Location == null ? null : new
            {
                sp.UserProfile.Location.Id,
                sp.UserProfile.Location.NameEn,
                sp.UserProfile.Location.NameTr,
                sp.UserProfile.Location.Code,
                sp.UserProfile.Location.Level
            },
            PreferredVenue = sp.UserProfile.PreferredVenue,
            AboutText = sp.UserProfile.AboutText,
            IsCoach = sp.UserProfile.IsCoach,
            IsAthlete = sp.UserProfile.IsAthlete,
            CoachStartYear = sp.UserProfile.CoachStartYear,
            AthleteStartYear = sp.UserProfile.AthleteStartYear,
            CoachHourlyRate = sp.UserProfile.CoachHourlyRate,
            CoachHourlyCurrency = sp.UserProfile.CoachHourlyCurrency,
            SportId = sp.SportId,
            SportName = sp.Sport!.Name,
            sp.Level,
            sp.Club,
            Ratings = new
            {
                sp.UserProfile.OverallRating,
                sp.UserProfile.RatingCount,
                sp.UserProfile.AvgReliability,
                sp.UserProfile.AvgSkillMatch,
                sp.UserProfile.AvgSportsmanship,
                sp.UserProfile.AvgCommunication
            }
        }).ToListAsync(ct);

        // One row per coach profile.
        var distinct = rows
            .GroupBy(r => r.ProfileId)
            .Select(g => g.OrderByDescending(x => x.Ratings.OverallRating).First())
            .ToList();

        var sortKey = (sort ?? "rating").Trim().ToLowerInvariant();
        var sorted = sortKey switch
        {
            "rate_asc" => distinct
                .OrderBy(r => r.CoachHourlyRate == null)
                .ThenBy(r => r.CoachHourlyRate)
                .ThenByDescending(r => r.Ratings.OverallRating)
                .ToList(),
            "rate_desc" => distinct
                .OrderBy(r => r.CoachHourlyRate == null)
                .ThenByDescending(r => r.CoachHourlyRate)
                .ThenByDescending(r => r.Ratings.OverallRating)
                .ToList(),
            "name" => distinct
                .OrderBy(r => r.DisplayName)
                .ToList(),
            "experience" => distinct
                .OrderBy(r => r.CoachStartYear == null)
                .ThenBy(r => r.CoachStartYear)
                .ThenByDescending(r => r.Ratings.OverallRating)
                .ToList(),
            _ => distinct
                .OrderByDescending(r => r.Ratings.OverallRating)
                .ThenByDescending(r => r.Ratings.RatingCount)
                .ThenBy(r => r.DisplayName)
                .ToList()
        };

        var total = sorted.Count;
        var pageRows = sorted.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        var profileIds = pageRows.Select(r => r.ProfileId).ToList();

        var pending = await _db.PartnerRequests.AsNoTracking()
            .Where(r =>
                r.FromUserProfileId == me.Id &&
                r.SportId == sportId &&
                r.Status == PartnerRequestStatus.Pending &&
                profileIds.Contains(r.ToUserProfileId))
            .Select(r => new { r.Id, r.ToUserProfileId, r.CreatedAt, r.Intent })
            .ToListAsync(ct);
        var pendingByTarget = pending
            .GroupBy(x => x.ToUserProfileId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.CreatedAt).First());

        var items = pageRows.Select(r => new
        {
            r.ProfileId,
            r.DisplayName,
            r.Location,
            r.PreferredVenue,
            r.AboutText,
            Roles = new
            {
                r.IsCoach,
                r.IsAthlete,
                r.CoachStartYear,
                r.AthleteStartYear,
                r.CoachHourlyRate,
                r.CoachHourlyCurrency
            },
            r.SportId,
            r.SportName,
            r.Level,
            r.Club,
            r.Ratings,
            PendingRequestId = pendingByTarget.TryGetValue(r.ProfileId, out var p) ? (Guid?)p.Id : null,
            PendingIntent = pendingByTarget.TryGetValue(r.ProfileId, out var p2) ? p2.Intent.ToString() : null,
            RequestSent = pendingByTarget.ContainsKey(r.ProfileId)
        }).ToList();

        return Ok(Paging.Result(items, total, page, pageSize));
    }

    private static List<string> ExpandAvailabilityDays(
        IEnumerable<UserLocationAvailability> windows,
        DateOnly from,
        DateOnly to,
        int maxDays)
    {
        var days = new List<string>();
        foreach (var w in windows.OrderBy(a => a.FromDate))
        {
            var start = w.FromDate < from ? from : w.FromDate;
            var end = w.ToDate > to ? to : w.ToDate;
            for (var d = start; d <= end; d = d.AddDays(1))
            {
                var iso = d.ToString("yyyy-MM-dd");
                if (days.Contains(iso)) continue;
                days.Add(iso);
                if (days.Count >= maxDays) return days;
            }
        }
        return days;
    }

    private async Task<Guid?> ResolveCountryId(Guid locationId, CancellationToken ct)
    {
        var loc = await _db.Locations.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == locationId, ct);
        if (loc is null) return null;
        if (loc.Level == 0) return loc.Id;
        if (loc.Level == 1) return loc.ParentId;
        return null;
    }

    /// <summary>Country → itself + cities; city → itself only (city-based model, no districts).</summary>
    private async Task<List<Guid>> ExpandLocationTree(Guid rootId, CancellationToken ct)
    {
        var childIds = await _db.Locations.AsNoTracking()
            .Where(l => l.ParentId == rootId && l.Level == 1)
            .Select(l => l.Id)
            .ToListAsync(ct);
        var ids = new List<Guid> { rootId };
        ids.AddRange(childIds);
        return ids;
    }

    [HttpGet("requests")]
    public async Task<ActionResult<object>> MyRequests(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] string? status = null,
        [FromQuery] string? direction = null,
        CancellationToken ct = default)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });
        (page, pageSize) = Paging.Normalize(page, pageSize);

        var q = _db.PartnerRequests.AsNoTracking()
            .Include(r => r.Sport)
            .Include(r => r.FromUserProfile)
            .Include(r => r.ToUserProfile)
            .Where(r => r.FromUserProfileId == me.Id || r.ToUserProfileId == me.Id);

        if (string.Equals(direction, "incoming", StringComparison.OrdinalIgnoreCase))
            q = q.Where(r => r.ToUserProfileId == me.Id);
        else if (string.Equals(direction, "outgoing", StringComparison.OrdinalIgnoreCase))
            q = q.Where(r => r.FromUserProfileId == me.Id);

        if (!string.IsNullOrWhiteSpace(status)
            && Enum.TryParse<PartnerRequestStatus>(status, ignoreCase: true, out var statusFilter))
        {
            q = q.Where(r => r.Status == statusFilter);
        }

        // One row per counterpart user (+ sport): keep the most recent request only.
        var latest = await q
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

        var deduped = latest
            .GroupBy(r =>
            {
                var otherId = r.FromUserProfileId == me.Id ? r.ToUserProfileId : r.FromUserProfileId;
                return (OtherId: otherId, r.SportId);
            })
            .Select(g => g.First()) // already ordered by CreatedAt desc
            .OrderByDescending(r => r.CreatedAt)
            .ToList();

        var total = deduped.Count;
        var pageItems = deduped
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new
            {
                r.Id,
                r.Status,
                r.Message,
                r.CreatedAt,
                r.RespondedAt,
                Sport = new { r.Sport!.Id, r.Sport.Name },
                Intent = r.Intent.ToString(),
                From = new
                {
                    r.FromUserProfile!.Id,
                    r.FromUserProfile.DisplayName,
                    r.FromUserProfile.OverallRating,
                    r.FromUserProfile.RatingCount,
                    r.FromUserProfile.IsCoach,
                    r.FromUserProfile.IsAthlete
                },
                To = new
                {
                    r.ToUserProfile!.Id,
                    r.ToUserProfile.DisplayName,
                    r.ToUserProfile.OverallRating,
                    r.ToUserProfile.RatingCount,
                    r.ToUserProfile.IsCoach,
                    r.ToUserProfile.IsAthlete
                },
                Direction = r.FromUserProfileId == me.Id ? "outgoing" : "incoming"
            })
            .ToList();

        return Ok(Paging.Result(pageItems, total, page, pageSize));
    }

    [HttpPost("requests")]
    public async Task<ActionResult<object>> CreateRequest([FromBody] PartnerRequestCreateDto dto, CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });
        if (!me.IsActive) return BadRequest(new { message = "Your account is inactive." });
        if (dto.ToUserProfileId == me.Id) return BadRequest(new { message = "Cannot request yourself." });
        if (dto.SportId == Guid.Empty) return BadRequest(new { message = "Sport is required." });

        var target = await _db.UserProfiles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == dto.ToUserProfileId, ct);
        if (target is null) return NotFound(new { message = "Partner not found." });
        if (!target.IsActive || target.IsAdmin)
            return BadRequest(new { message = "That profile cannot receive partner requests." });

        var sportOk = await _db.Sports.AsNoTracking()
            .AnyAsync(s => s.Id == dto.SportId && s.IsActive, ct);
        if (!sportOk) return BadRequest(new { message = "Sport not found." });

        // Same direction rows (for reuse) + either direction active (Pending/Accepted).
        var pairRows = await _db.PartnerRequests
            .Where(r =>
                r.SportId == dto.SportId &&
                ((r.FromUserProfileId == me.Id && r.ToUserProfileId == dto.ToUserProfileId) ||
                 (r.FromUserProfileId == dto.ToUserProfileId && r.ToUserProfileId == me.Id)))
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

        if (pairRows.Any(r => r.Status is PartnerRequestStatus.Pending or PartnerRequestStatus.Accepted))
            return Conflict(new { message = "A pending or accepted partnership already exists with this player." });

        var existing = pairRows
            .Where(r => r.FromUserProfileId == me.Id && r.ToUserProfileId == dto.ToUserProfileId)
            .ToList();

        // Reuse the latest cancelled/rejected row instead of stacking duplicates.
        var reusable = existing.FirstOrDefault(r =>
            r.Status is PartnerRequestStatus.Cancelled or PartnerRequestStatus.Rejected);
        var message = string.IsNullOrWhiteSpace(dto.Message) ? null : dto.Message.Trim();
        if (message is { Length: > 1000 })
            return BadRequest(new { message = "Request message is too long (max 1000)." });

        var intent = PartnerRequestIntent.Partner;
        if (!string.IsNullOrWhiteSpace(dto.Intent)
            && Enum.TryParse<PartnerRequestIntent>(dto.Intent.Trim(), ignoreCase: true, out var parsed))
        {
            intent = parsed;
        }

        // Lesson / contact only make sense toward coaches.
        if (intent is PartnerRequestIntent.Lesson or PartnerRequestIntent.Contact && !target.IsCoach)
            return BadRequest(new { message = "Lesson and contact requests are for coaches only." });

        PartnerRequest req;
        if (reusable is not null)
        {
            reusable.Status = PartnerRequestStatus.Pending;
            reusable.Message = message;
            reusable.Intent = intent;
            reusable.CreatedAt = DateTimeOffset.UtcNow;
            reusable.RespondedAt = null;
            req = reusable;
        }
        else
        {
            req = new PartnerRequest
            {
                Id = Guid.NewGuid(),
                FromUserProfileId = me.Id,
                ToUserProfileId = dto.ToUserProfileId,
                SportId = dto.SportId,
                Message = message,
                Intent = intent,
                Status = PartnerRequestStatus.Pending,
                CreatedAt = DateTimeOffset.UtcNow
            };
            _db.PartnerRequests.Add(req);
        }

        var (title, body) = intent switch
        {
            PartnerRequestIntent.Lesson => ("Yeni ders talebi", $"{me.DisplayName} ders talebi gönderdi."),
            PartnerRequestIntent.Contact => ("İletişim isteği", $"{me.DisplayName} iletişime geçmek istiyor."),
            _ => ("Yeni partner isteği", $"{me.DisplayName} sana partner isteği gönderdi.")
        };
        _db.Notifications.Add(NotificationWriter.Create(
            dto.ToUserProfileId,
            NotificationKind.PartnerRequest,
            title,
            body,
            "/requests",
            req.Id));
        await _db.SaveChangesAsync(ct);
        return Ok(new { req.Id, req.Status, req.Intent });
    }

    [HttpPost("requests/{id:guid}/respond")]
    public async Task<IActionResult> Respond(Guid id, [FromBody] PartnerRespondDto dto, CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });

        var req = await _db.PartnerRequests.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (req is null) return NotFound();
        if (req.ToUserProfileId != me.Id) return Forbid();
        if (req.Status != PartnerRequestStatus.Pending) return BadRequest(new { message = "Not pending." });

        req.Status = dto.Accept ? PartnerRequestStatus.Accepted : PartnerRequestStatus.Rejected;
        req.RespondedAt = DateTimeOffset.UtcNow;

        _db.Notifications.Add(NotificationWriter.Create(
            req.FromUserProfileId,
            NotificationKind.PartnerRequest,
            dto.Accept ? "Partner isteği kabul edildi" : "Partner isteği reddedildi",
            dto.Accept
                ? $"{me.DisplayName} partner isteğini kabul etti."
                : $"{me.DisplayName} partner isteğini reddetti.",
            dto.Accept ? "/messages" : "/requests",
            req.Id));

        await _db.SaveChangesAsync(ct);
        if (dto.Accept) _homeCache.InvalidateHome();
        return Ok(new { req.Id, req.Status });
    }

    /// <summary>Sender withdraws a pending partner request.</summary>
    [HttpPost("requests/{id:guid}/withdraw")]
    public async Task<IActionResult> Withdraw(Guid id, CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });

        var req = await _db.PartnerRequests.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (req is null) return NotFound();
        if (req.FromUserProfileId != me.Id) return Forbid();
        if (req.Status != PartnerRequestStatus.Pending) return BadRequest(new { message = "Only pending requests can be withdrawn." });

        req.Status = PartnerRequestStatus.Cancelled;
        req.RespondedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok(new { req.Id, req.Status });
    }
}

public record PartnerRequestCreateDto(Guid ToUserProfileId, Guid SportId, string? Message, string? Intent = null);
public record PartnerRespondDto(bool Accept);
