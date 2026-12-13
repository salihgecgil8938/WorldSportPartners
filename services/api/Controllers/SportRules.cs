using WorldSportPartners.Domain.Entities;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Controllers;

internal static class SportRules
{
    public const string ProtectedCode = "table-tennis";
    public const string ProtectedCodeKey = "sport_protected";
    public const string InUseCodeKey = "sport_in_use";

    public static bool IsProtected(Sport sport) =>
        IsProtected(sport.Id, sport.Code);

    public static bool IsProtected(Guid id, string? code) =>
        id == SportSeed.TableTennisId ||
        string.Equals(code, ProtectedCode, StringComparison.OrdinalIgnoreCase);

    public static object ProtectedPayload(string message) => new
    {
        code = ProtectedCodeKey,
        message
    };

    public static object InUsePayload(int profileCount, int requestCount) => new
    {
        code = InUseCodeKey,
        message = "Sport is in use. Deactivate it instead of deleting.",
        profileCount,
        requestCount
    };
}
