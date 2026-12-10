using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Domain.Entities;
using WorldSportPartners.Domain.Enums;
using WorldSportPartners.Api.Services;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Route("api/contact")]
public class ContactController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITurnstileValidator _turnstile;

    public ContactController(AppDbContext db, ITurnstileValidator turnstile)
    {
        _db = db;
        _turnstile = turnstile;
    }

    [HttpGet("captcha-sitekey")]
    [AllowAnonymous]
    public IActionResult CaptchaSiteKey() => Ok(new { siteKey = _turnstile.SiteKey });

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Submit([FromBody] ContactSubmitDto dto, CancellationToken ct)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        if (!await _turnstile.ValidateAsync(dto.CaptchaToken, ip, ct))
            return BadRequest(new { message = "Captcha validation failed." });

        var fullName = (dto.FullName ?? "").Trim();
        var email = (dto.Email ?? "").Trim().ToLowerInvariant();
        var subject = (dto.Subject ?? "").Trim();
        var message = (dto.Message ?? "").Trim();
        var phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim();

        if (fullName.Length < 2)
            return BadRequest(new { message = "Full name is required." });
        if (email.Length < 5 || !email.Contains('@'))
            return BadRequest(new { message = "A valid email is required." });
        if (subject.Length < 3)
            return BadRequest(new { message = "Subject must be at least 3 characters." });
        if (message.Length < 10)
            return BadRequest(new { message = "Message must be at least 10 characters." });

        if (!Enum.TryParse<ContactInquiryKind>(dto.Kind ?? "Request", ignoreCase: true, out var kind))
            kind = ContactInquiryKind.Request;

        Guid? profileId = null;
        var sub = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(sub))
        {
            profileId = await _db.UserProfiles.AsNoTracking()
                .Where(p => p.IdentityUserId == sub)
                .Select(p => (Guid?)p.Id)
                .FirstOrDefaultAsync(ct);
        }

        _db.ContactInquiries.Add(new ContactInquiry
        {
            Id = Guid.NewGuid(),
            Kind = kind,
            FullName = fullName,
            Email = email,
            Phone = phone,
            Subject = subject,
            Message = message,
            UserProfileId = profileId,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync(ct);
        return Ok(new { message = "Inquiry received." });
    }
}

public record ContactSubmitDto(
    string? Kind,
    string FullName,
    string Email,
    string? Phone,
    string Subject,
    string Message,
    string? CaptchaToken);
