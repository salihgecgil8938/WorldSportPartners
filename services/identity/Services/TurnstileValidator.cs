namespace WorldSportPartners.Identity.Services;

public class TurnstileOptions
{
    public string SiteKey { get; set; } = "";
    public string SecretKey { get; set; } = "";
}

public interface ITurnstileValidator
{
    Task<bool> ValidateAsync(string? token, string? remoteIp, CancellationToken ct = default);
    string SiteKey { get; }
}

/// <summary>
/// Captcha disabled — always allows requests. Kept so DI and old clients stay compatible.
/// </summary>
public class TurnstileValidator : ITurnstileValidator
{
    public string SiteKey => "";

    public Task<bool> ValidateAsync(string? token, string? remoteIp, CancellationToken ct = default)
        => Task.FromResult(true);
}
