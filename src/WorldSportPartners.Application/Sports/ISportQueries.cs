using WorldSportPartners.Domain.Entities;

namespace WorldSportPartners.Application.Sports;

public interface ISportQueries
{
    Task<IReadOnlyList<Sport>> GetActiveSportsAsync(CancellationToken cancellationToken = default);
}
