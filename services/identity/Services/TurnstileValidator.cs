using System.Text.Json;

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

public class TurnstileValidator : ITurnstileValidator
{
    private readonly TurnstileOptions _options;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<TurnstileValidator> _logger;
    private readonly IHostEnvironment _env;

    public TurnstileValidator(
        Microsoft.Extensions.Options.IOptions<TurnstileOptions> options,
        IHttpClientFactory httpClientFactory,
        ILogger<TurnstileValidator> logger,
        IHostEnvironment env)
    {
        _options = options.Value;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _env = env;
    }

    public string SiteKey => _options.SiteKey;

    public async Task<bool> ValidateAsync(string? token, string? remoteIp, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_options.SecretKey))
        {
            // Local/dev without keys: accept only explicit test token
            if (_env.IsDevelopment() && token == "dev-bypass")
            {
                _logger.LogWarning("Turnstile secret missing — accepting dev-bypass token.");
                return true;
            }
            _logger.LogError("Turnstile SecretKey is not configured.");
            return false;
        }

        if (string.IsNullOrWhiteSpace(token)) return false;

        var client = _httpClientFactory.CreateClient();
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["secret"] = _options.SecretKey,
            ["response"] = token,
            ["remoteip"] = remoteIp ?? ""
        });

        using var response = await client.PostAsync("https://challenges.cloudflare.com/turnstile/v0/siteverify", content, ct);
        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.TryGetProperty("success", out var success) && success.GetBoolean();
    }
}
