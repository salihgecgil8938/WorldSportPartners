using WorldSportPartners.Domain;

namespace WorldSportPartners.Application.Profiles;

public static class ProfileRoleRules
{
    public const int MinStartYear = 1950;

    public static string? Validate(
        bool isCoach,
        bool isAthlete,
        int? coachStartYear,
        int? athleteStartYear,
        decimal? coachHourlyRate,
        string? coachHourlyCurrency)
    {
        if (!isCoach && !isAthlete)
            return "Select at least one role: coach and/or athlete.";

        var maxYear = DateTime.UtcNow.Year + 1;

        if (isCoach)
        {
            if (!coachStartYear.HasValue)
                return "Coach start year is required.";
            if (coachStartYear < MinStartYear || coachStartYear > maxYear)
                return $"Coach start year must be between {MinStartYear} and {maxYear}.";
        }

        if (isAthlete)
        {
            if (!athleteStartYear.HasValue)
                return "Athlete start year is required.";
            if (athleteStartYear < MinStartYear || athleteStartYear > maxYear)
                return $"Athlete start year must be between {MinStartYear} and {maxYear}.";
        }

        if (coachHourlyRate.HasValue)
        {
            if (!isCoach)
                return "Hourly rate is only for coaches.";
            if (coachHourlyRate.Value < 0 || coachHourlyRate.Value > 100_000)
                return "Hourly rate is out of range.";
            if (string.IsNullOrWhiteSpace(coachHourlyCurrency) || !CurrencyDefaults.IsSupported(coachHourlyCurrency))
                return "A supported currency is required when setting an hourly rate (TRY, EUR, USD, GBP).";
        }

        if (!string.IsNullOrWhiteSpace(coachHourlyCurrency) && !CurrencyDefaults.IsSupported(coachHourlyCurrency))
            return "Unsupported currency. Use TRY, EUR, USD, or GBP.";

        return null;
    }

    public static string NormalizeCurrency(string? currency) =>
        string.IsNullOrWhiteSpace(currency) ? "" : currency.Trim().ToUpperInvariant();
}
