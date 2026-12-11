using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using OpenIddict.Validation.AspNetCore;
using WorldSportPartners.Identity.Data;
using WorldSportPartners.Identity.Services;

namespace WorldSportPartners.Identity.Controllers;

[ApiController]
[Route("account")]
public class AccountController : ControllerBase
{
    private const int AboutMinLength = 20;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAppEmailSender _emailSender;
    private readonly ITurnstileValidator _turnstile;
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        IAppEmailSender emailSender,
        ITurnstileValidator turnstile,
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _emailSender = emailSender;
        _turnstile = turnstile;
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    [HttpGet("captcha-sitekey")]
    [AllowAnonymous]
    public IActionResult CaptchaSiteKey() => Ok(new { siteKey = _turnstile.SiteKey });

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto, CancellationToken ct)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        if (!await _turnstile.ValidateAsync(dto.CaptchaToken, ip, ct))
        {
            return BadRequest(new { message = "Captcha validation failed." });
        }

        if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
        {
            return BadRequest(new { message = "Email and password required." });
        }

        var email = AccountEmail.Normalize(dto.Email);
        if (!email.Contains('@'))
        {
            return BadRequest(new { message = "A valid email is required." });
        }

        if (dto.Password != dto.ConfirmPassword)
        {
            return BadRequest(new { message = "Passwords do not match." });
        }

        if (dto.Password.Length < 8)
        {
            return BadRequest(new { message = "Password must be at least 8 characters." });
        }

        if (string.IsNullOrWhiteSpace(dto.DisplayName))
        {
            return BadRequest(new { message = "Display name is required." });
        }

        var about = (dto.AboutText ?? string.Empty).Trim();
        if (about.Length < AboutMinLength)
        {
            return BadRequest(new { message = $"About / sports history must be at least {AboutMinLength} characters." });
        }

        if (dto.SportId == Guid.Empty)
        {
            return BadRequest(new { message = "Sport is required." });
        }

        if (!dto.LocationId.HasValue || dto.LocationId == Guid.Empty)
        {
            return BadRequest(new { message = "Country and city are required." });
        }

        if (!dto.AcceptPrivacy || !dto.AcceptMessagingRules)
        {
            return BadRequest(new { message = "You must accept privacy and messaging rules to register." });
        }

        var isCoach = dto.IsCoach;
        var isAthlete = dto.IsAthlete;
        if (!isCoach && !isAthlete) isAthlete = true;
        if (isCoach && !dto.CoachStartYear.HasValue)
        {
            return BadRequest(new { message = "Coach start year is required." });
        }
        if (isAthlete && !dto.AthleteStartYear.HasValue)
        {
            return BadRequest(new { message = "Athlete start year is required." });
        }

        var existing = await _userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            return Conflict(new { message = "An account with this email already exists." });
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = false
        };

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
        {
            var duplicate = result.Errors.Any(e =>
                e.Code is "DuplicateUserName" or "DuplicateEmail");
            if (duplicate)
            {
                return Conflict(new { message = "An account with this email already exists." });
            }

            return BadRequest(new { message = "Registration failed.", errors = result.Errors.Select(e => e.Description) });
        }

        await _userManager.AddToRoleAsync(user, "User");

        try
        {
            await BootstrapProfileAsync(user, dto, about, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Profile bootstrap failed for {UserId}; rolling back identity user.", user.Id);
            await _userManager.DeleteAsync(user);
            return StatusCode(502, new { message = "Could not create athlete profile. Registration rolled back.", detail = ex.Message });
        }

        try
        {
            await SendConfirmationEmailAsync(user, ct);
        }
        catch (Exception ex)
        {
            return StatusCode(502, new { message = "User created but email could not be sent.", detail = ex.Message, userId = user.Id });
        }

        return Ok(new { message = "Registered. Check email to confirm.", userId = user.Id });
    }

    private string IdentityPublicBase()
    {
        var issuer = (_configuration["Auth:Issuer"] ?? "").Trim().TrimEnd('/');
        if (!string.IsNullOrWhiteSpace(issuer)) return issuer;
        return $"{Request.Scheme}://{Request.Host}";
    }

    private string WebPublicBase() =>
        (_configuration["Web:PublicBaseUrl"] ?? "http://localhost:5173").Trim().TrimEnd('/');

    private async Task SendConfirmationEmailAsync(ApplicationUser user, CancellationToken ct)
    {
        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encoded = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        // Point at Identity (server-side GET) so Hotmail/Outlook Safe Links and clients
        // that strip SPA JS still confirm without relying on ephemeral browser CORS.
        var link =
            $"{IdentityPublicBase()}/account/confirm-email?userId={Uri.EscapeDataString(user.Id)}&token={Uri.EscapeDataString(encoded)}";

        var html = $"""
            <p>Welcome to Table Tennis Community / Masa Tenisi Camiası'na hoş geldiniz.</p>
            <p><a href="{HtmlEncoder.Default.Encode(link)}">Confirm email / E-postayı doğrula</a></p>
            <p style="word-break:break-all;font-size:12px;color:#666">{HtmlEncoder.Default.Encode(link)}</p>
            """;

        await _emailSender.SendAsync(user.Email!, "Confirm your email / E-posta onayı", html, ct);
    }

    private static string NormalizeToken(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        // Hotmail/Outlook sometimes inject whitespace or turn '+' into space in query values.
        return new string(raw.Where(c => !char.IsWhiteSpace(c)).ToArray());
    }

    private static bool TryDecodeToken(string encoded, out string token, out string? error)
    {
        token = string.Empty;
        error = null;
        var cleaned = NormalizeToken(encoded);
        if (cleaned.Length == 0)
        {
            error = "Missing token.";
            return false;
        }

        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(cleaned));
            return true;
        }
        catch (Exception)
        {
            try
            {
                var unescaped = Uri.UnescapeDataString(cleaned);
                token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(NormalizeToken(unescaped)));
                return true;
            }
            catch (Exception ex)
            {
                error = $"Invalid token encoding: {ex.Message}";
                return false;
            }
        }
    }

    private async Task<(bool ok, string message)> ConfirmEmailCoreAsync(string? userId, string? encodedToken)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(encodedToken))
            return (false, "User id and token are required.");

        var user = await _userManager.FindByIdAsync(userId.Trim());
        if (user is null) return (false, "User not found.");

        if (await _userManager.IsEmailConfirmedAsync(user))
            return (true, "Email already confirmed.");

        if (!TryDecodeToken(encodedToken, out var token, out var decodeError))
            return (false, decodeError ?? "Invalid token.");

        var result = await _userManager.ConfirmEmailAsync(user, token);
        if (result.Succeeded) return (true, "Email confirmed.");

        // Token may already have been consumed by a Safe Links prefetch — re-check.
        if (await _userManager.IsEmailConfirmedAsync(user))
            return (true, "Email already confirmed.");

        var detail = string.Join(" ", result.Errors.Select(e => e.Description));
        return (false, string.IsNullOrWhiteSpace(detail) ? "Confirmation failed." : detail);
    }

    private async Task BootstrapProfileAsync(ApplicationUser user, RegisterDto dto, string about, CancellationToken ct)
    {
        var apiBase = (_configuration["Api:BaseUrl"] ?? "http://localhost:5100").TrimEnd('/');
        var bootstrapKey = _configuration["Api:BootstrapKey"] ?? "";
        if (string.IsNullOrWhiteSpace(bootstrapKey))
        {
            throw new InvalidOperationException("Api:BootstrapKey is not configured.");
        }

        var client = _httpClientFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{apiBase}/api/profiles/bootstrap");
        request.Headers.TryAddWithoutValidation("X-Bootstrap-Key", bootstrapKey);
        var isCoach = dto.IsCoach;
        var isAthlete = dto.IsAthlete;
        if (!isCoach && !isAthlete) isAthlete = true;

        request.Content = JsonContent.Create(new
        {
            identityUserId = user.Id,
            email = user.Email!,
            displayName = dto.DisplayName.Trim(),
            aboutText = about,
            sportId = dto.SportId,
            level = string.IsNullOrWhiteSpace(dto.Level) ? "intermediate" : dto.Level.Trim(),
            locationId = dto.LocationId,
            preferredVenue = string.IsNullOrWhiteSpace(dto.PreferredVenue) ? null : dto.PreferredVenue.Trim(),
            club = string.IsNullOrWhiteSpace(dto.Club) ? null : dto.Club.Trim(),
            acceptPrivacy = true,
            acceptMessagingRules = true,
            isCoach,
            isAthlete,
            coachStartYear = isCoach ? dto.CoachStartYear : null,
            athleteStartYear = isAthlete ? dto.AthleteStartYear : null,
            coachHourlyRate = isCoach ? dto.CoachHourlyRate : null,
            coachHourlyCurrency = isCoach ? dto.CoachHourlyCurrency : null
        });

        using var response = await client.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException($"API bootstrap returned {(int)response.StatusCode}: {body}");
        }
    }

    /// <summary>
    /// Email clients / Safe Links hit this GET. Confirms server-side then redirects to the SPA.
    /// </summary>
    [HttpGet("confirm-email")]
    [AllowAnonymous]
    public async Task<IActionResult> ConfirmEmailGet([FromQuery] string? userId, [FromQuery] string? token)
    {
        var (ok, message) = await ConfirmEmailCoreAsync(userId, token);
        var web = WebPublicBase();
        var status = ok ? "ok" : "fail";
        var url =
            $"{web}/confirm-email?status={Uri.EscapeDataString(status)}&message={Uri.EscapeDataString(message)}";
        if (!ok)
            _logger.LogWarning("Email confirmation GET failed for {UserId}: {Message}", userId, message);
        return Redirect(url);
    }

    [HttpPost("confirm-email")]
    [AllowAnonymous]
    public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailDto dto)
    {
        var (ok, message) = await ConfirmEmailCoreAsync(dto.UserId, dto.Token);
        if (!ok)
        {
            _logger.LogWarning("Email confirmation POST failed for {UserId}: {Message}", dto.UserId, message);
            return BadRequest(new { message });
        }

        return Ok(new { message });
    }

    /// <summary>
    /// Resend confirmation mail (captcha required). Always returns a generic message.
    /// </summary>
    [HttpPost("resend-confirmation")]
    [AllowAnonymous]
    public async Task<IActionResult> ResendConfirmation([FromBody] ResendConfirmationDto dto, CancellationToken ct)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        if (!await _turnstile.ValidateAsync(dto.CaptchaToken, ip, ct))
            return BadRequest(new { message = "Captcha validation failed." });

        var email = (dto.Email ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(email))
            return BadRequest(new { message = "Email required." });

        var user = await _userManager.FindByEmailAsync(email);
        if (user is not null && !await _userManager.IsEmailConfirmedAsync(user))
        {
            try
            {
                await SendConfirmationEmailAsync(user, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Resend confirmation failed for {Email}", email);
                return StatusCode(502, new { message = "Could not send confirmation email." });
            }
        }

        return Ok(new { message = "If an unconfirmed account exists for that email, a new link was sent." });
    }

    /// <summary>
    /// Always returns a generic success so callers cannot probe which emails exist.
    /// Requires Turnstile when configured.
    /// </summary>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto, CancellationToken ct)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        if (!await _turnstile.ValidateAsync(dto.CaptchaToken, ip, ct))
        {
            return BadRequest(new { message = "Captcha validation failed." });
        }

        var email = (dto.Email ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest(new { message = "Email required." });
        }

        var user = await _userManager.FindByEmailAsync(email);
        if (user is not null && await _userManager.IsEmailConfirmedAsync(user))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encoded = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var webBase = _configuration["Web:PublicBaseUrl"] ?? "http://localhost:5173";
            var link = $"{webBase}/reset-password?userId={Uri.EscapeDataString(user.Id)}&token={encoded}";

            var html = $"""
                <p>Password reset / Şifre sıfırlama</p>
                <p>Use this secure link to choose a new password / Yeni şifreni bu güvenli bağlantı ile belirle:</p>
                <p><a href="{HtmlEncoder.Default.Encode(link)}">Reset password / Şifreyi sıfırla</a></p>
                <p>If you did not request this, ignore this email. / Bu isteği sen yapmadıysan e-postayı yok say.</p>
                """;

            try
            {
                await _emailSender.SendAsync(user.Email!, "Reset your password / Şifre sıfırlama", html, ct);
            }
            catch (Exception ex)
            {
                // Still return generic OK — avoid leaking delivery state for a valid mailbox.
                return StatusCode(502, new { message = "Could not send reset email.", detail = ex.Message });
            }
        }

        return Ok(new { message = "If an account exists for that email, a reset link was sent." });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.UserId) || string.IsNullOrWhiteSpace(dto.Token) || string.IsNullOrWhiteSpace(dto.NewPassword))
        {
            return BadRequest(new { message = "User, token and new password are required." });
        }

        if (dto.NewPassword.Length < 8)
        {
            return BadRequest(new { message = "Password must be at least 8 characters." });
        }

        var user = await _userManager.FindByIdAsync(dto.UserId);
        if (user is null)
        {
            return BadRequest(new { message = "Invalid or expired reset link." });
        }

        string token;
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(dto.Token));
        }
        catch
        {
            return BadRequest(new { message = "Invalid or expired reset link." });
        }

        var result = await _userManager.ResetPasswordAsync(user, token, dto.NewPassword);
        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                message = "Password reset failed.",
                errors = result.Errors.Select(e => e.Description)
            });
        }

        return Ok(new { message = "Password updated." });
    }

    [HttpGet("me")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
    public async Task<IActionResult> Me()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (id is null) return Unauthorized();
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return Unauthorized();
        var roles = await _userManager.GetRolesAsync(user);
        return Ok(new { user.Id, user.Email, user.EmailConfirmed, roles });
    }

    /// <summary>Admin sets a user's password directly (no email reset link).</summary>
    [HttpPost("admin/set-password")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = "Admin")]
    public async Task<IActionResult> AdminSetPassword([FromBody] AdminSetPasswordDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.UserId) || string.IsNullOrWhiteSpace(dto.NewPassword))
            return BadRequest(new { message = "User id and new password are required." });
        if (dto.NewPassword.Length < 8)
            return BadRequest(new { message = "Password must be at least 8 characters." });

        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!string.IsNullOrEmpty(actorId) &&
            string.Equals(actorId, dto.UserId, StringComparison.Ordinal))
        {
            return BadRequest(new { message = "Use a separate flow to change your own password." });
        }

        var user = await _userManager.FindByIdAsync(dto.UserId);
        if (user is null) return NotFound(new { message = "User not found." });

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, dto.NewPassword);
        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                message = "Password update failed.",
                errors = result.Errors.Select(e => e.Description)
            });
        }

        _logger.LogInformation("Admin {AdminId} set password for user {UserId}", actorId, user.Id);
        return Ok(new { message = "Password updated." });
    }

    /// <summary>Admin reads Identity user email confirmation status.</summary>
    [HttpGet("admin/users/{userId}")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = "Admin")]
    public async Task<IActionResult> AdminGetUser(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return BadRequest(new { message = "User id is required." });

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return NotFound(new { message = "User not found." });

        var roles = await _userManager.GetRolesAsync(user);
        return Ok(new { user.Id, user.Email, user.EmailConfirmed, roles });
    }

    /// <summary>Admin sets EmailConfirmed (mail verification) without sending a new email.</summary>
    [HttpPost("admin/set-email-confirmed")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = "Admin")]
    public async Task<IActionResult> AdminSetEmailConfirmed([FromBody] AdminSetEmailConfirmedDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.UserId))
            return BadRequest(new { message = "User id is required." });

        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var user = await _userManager.FindByIdAsync(dto.UserId);
        if (user is null) return NotFound(new { message = "User not found." });

        if (user.EmailConfirmed == dto.EmailConfirmed)
            return Ok(new { message = "Email confirmation unchanged.", emailConfirmed = user.EmailConfirmed });

        user.EmailConfirmed = dto.EmailConfirmed;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                message = "Email confirmation update failed.",
                errors = result.Errors.Select(e => e.Description)
            });
        }

        _logger.LogInformation(
            "Admin {AdminId} set EmailConfirmed={Confirmed} for user {UserId}",
            actorId, dto.EmailConfirmed, user.Id);
        return Ok(new { message = "Email confirmation updated.", emailConfirmed = user.EmailConfirmed });
    }

    /// <summary>Admin hard-deletes an Identity user (login account).</summary>
    [HttpDelete("admin/users/{userId}")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = "Admin")]
    public async Task<IActionResult> AdminDeleteUser(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return BadRequest(new { message = "User id is required." });

        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!string.IsNullOrEmpty(actorId) &&
            string.Equals(actorId, userId, StringComparison.Ordinal))
        {
            return BadRequest(new { message = "You cannot delete your own admin account." });
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return NotFound(new { message = "User not found." });

        if (await _userManager.IsInRoleAsync(user, "Admin"))
        {
            var admins = await _userManager.GetUsersInRoleAsync("Admin");
            if (admins.Count <= 1)
                return BadRequest(new { message = "Cannot delete the last admin account." });
        }

        var result = await _userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                message = "Identity user delete failed.",
                errors = result.Errors.Select(e => e.Description)
            });
        }

        _logger.LogInformation("Admin {AdminId} hard-deleted Identity user {UserId}", actorId, userId);
        return NoContent();
    }
}

public record RegisterDto(
    string Email,
    string Password,
    string ConfirmPassword,
    string DisplayName,
    string AboutText,
    Guid SportId,
    string? Level,
    Guid? LocationId,
    string? PreferredVenue,
    string? Club,
    bool AcceptPrivacy,
    bool AcceptMessagingRules,
    string? CaptchaToken,
    bool IsCoach = false,
    bool IsAthlete = true,
    int? CoachStartYear = null,
    int? AthleteStartYear = null,
    decimal? CoachHourlyRate = null,
    string? CoachHourlyCurrency = null);

public record ConfirmEmailDto(string UserId, string Token);
public record ResendConfirmationDto(string Email, string? CaptchaToken);
public record ForgotPasswordDto(string Email, string? CaptchaToken);
public record ResetPasswordDto(string UserId, string Token, string NewPassword);
public record AdminSetPasswordDto(string UserId, string NewPassword);
public record AdminSetEmailConfirmedDto(string UserId, bool EmailConfirmed);

internal static class AccountEmail
{
    public static string Normalize(string email) => email.Trim().ToLowerInvariant();
}
