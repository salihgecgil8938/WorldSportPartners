namespace WorldSportPartners.Api.Controllers;

internal static class Paging
{
    public static (int page, int pageSize) Normalize(int page, int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 20;
        if (pageSize > 100) pageSize = 100;
        return (page, pageSize);
    }

    public static object Result<T>(IReadOnlyList<T> items, int total, int page, int pageSize) => new
    {
        items,
        total,
        page,
        pageSize,
        totalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize)
    };
}
