namespace WorldSportPartners.Api.Controllers;

internal static class Paging
{
    private static readonly int[] AllowedPageSizes = [10, 25, 50, 100];

    public static (int page, int pageSize) Normalize(int page, int pageSize)
    {
        if (page < 1) page = 1;
        if (!AllowedPageSizes.Contains(pageSize))
            pageSize = 50;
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
