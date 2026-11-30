using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Application.Sports;
using WorldSportPartners.Domain.Entities;

namespace WorldSportPartners.Infrastructure.Persistence;

public class SportQueries : ISportQueries
{
    private readonly AppDbContext _db;

    public SportQueries(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Sport>> GetActiveSportsAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Sports
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
    }
}
