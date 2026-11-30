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
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAppEmailSender _emailSender;
    private readonly ITurnstileValidator _turnstile;
    private readonly IConfiguration _configuration;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        IAppEmailSender emailSender,
        ITurnstileValidator turnstile,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _emailSender = emailSender;
        _turnstile = turnstile;
        _configuration = configuration;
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

        var user = new ApplicationUser
        {
            UserName = dto.Email.Trim(),
            Email = dto.Email.Trim(),
            EmailConfirmed = false
        };

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
        {
            return BadRequest(new { message = "Registration failed.", errors = result.Errors.Select(e => e.Description) });
        }

        await _userManager.AddToRoleAsync(user, "User");

        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encoded = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var webBase = _configuration["Web:PublicBaseUrl"] ?? "http://localhost:5173";
        var link = $"{webBase}/confirm-email?userId={Uri.EscapeDataString(user.Id)}&token={encoded}";

        var html = $"""
            <p>Welcome to WorldSportPartners / WorldSportPartners'a hoş geldiniz.</p>
            <p><a href="{HtmlEncoder.Default.Encode(link)}">Confirm email / E-postayı doğrula</a></p>
            """;

        try
        {
            await _emailSender.SendAsync(user.Email!, "Confirm your email / E-posta onayı", html, ct);
        }
        catch (Exception ex)
        {
            return StatusCode(502, new { message = "User created but email could not be sent.", detail = ex.Message, userId = user.Id });
        }

        return Ok(new { message = "Registered. Check email to confirm.", userId = user.Id });
    }

    [HttpPost("confirm-email")]
    [AllowAnonymous]
    public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailDto dto)
    {
        var user = await _userManager.FindByIdAsync(dto.UserId);
        if (user is null) return NotFound();

        var token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(dto.Token));
        var result = await _userManager.ConfirmEmailAsync(user, token);
        if (!result.Succeeded)
        {
            return BadRequest(new { message = "Confirmation failed.", errors = result.Errors.Select(e => e.Description) });
        }

        return Ok(new { message = "Email confirmed." });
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
}

public record RegisterDto(string Email, string Password, string? DisplayName, string? CaptchaToken);
public record ConfirmEmailDto(string UserId, string Token);
