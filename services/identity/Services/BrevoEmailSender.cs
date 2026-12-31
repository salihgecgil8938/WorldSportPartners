using System.Net.Http.Json;

namespace WorldSportPartners.Identity.Services;

public class BrevoOptions
{
    public string ApiKey { get; set; } = "";
    public string From { get; set; } = "";
    public string FromName { get; set; } = "Table Tennis Community";
}

public class BrevoEmailSender : IAppEmailSender
{
    private readonly BrevoOptions _brevo;
    private readonly SmtpOptions _smtp;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<BrevoEmailSender> _logger;

    public BrevoEmailSender(
        Microsoft.Extensions.Options.IOptions<BrevoOptions> brevo,
        Microsoft.Extensions.Options.IOptions<SmtpOptions> smtp,
        IHttpClientFactory httpClientFactory,
        ILogger<BrevoEmailSender> logger)
    {
        _brevo = brevo.Value;
        _smtp = smtp.Value;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
    {
        var from = string.IsNullOrWhiteSpace(_brevo.From) ? _smtp.From : _brevo.From;
        var client = _httpClientFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email");
        request.Headers.TryAddWithoutValidation("api-key", _brevo.ApiKey);
        request.Content = JsonContent.Create(new
        {
            sender = new { name = _brevo.FromName, email = from },
            to = new[] { new { email = to } },
            subject,
            htmlContent = htmlBody
        });

        using var response = await client.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Brevo send failed ({Status}): {Body}", (int)response.StatusCode, body);
            throw new InvalidOperationException("Email delivery failed.");
        }

        _logger.LogInformation("Email sent to {To} via Brevo HTTPS API", to);
    }
}
