namespace WorldSportPartners.Domain;

/// <summary>
/// Default hourly-rate currency from ISO 3166-1 country code. User may override.
/// </summary>
public static class CurrencyDefaults
{
    private static readonly HashSet<string> Eurozone = new(StringComparer.OrdinalIgnoreCase)
    {
        "AT", "BE", "CY", "DE", "EE", "ES", "FI", "FR", "GR", "HR", "IE", "IT",
        "LT", "LU", "LV", "MT", "NL", "PT", "SI", "SK",
        // Non-euro EU / Europe commonly priced in EUR for this app
        "BG", "CZ", "DK", "HU", "PL", "RO", "SE", "CH", "NO", "IS", "AL", "BA",
        "ME", "MK", "RS", "XK", "UA", "MD", "GE", "AM", "AZ"
    };

    public static string FromCountryCode(string? countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode)) return "EUR";
        var code = countryCode.Trim().ToUpperInvariant();
        return code switch
        {
            "TR" => "TRY",
            "US" => "USD",
            "GB" => "GBP",
            _ when Eurozone.Contains(code) => "EUR",
            _ => "EUR"
        };
    }

    public static readonly string[] Supported =
    [
        "TRY", "EUR", "USD", "GBP"
    ];

    public static bool IsSupported(string? currency) =>
        !string.IsNullOrWhiteSpace(currency)
        && Supported.Contains(currency.Trim().ToUpperInvariant());
}
