using TrailRunLogger.Models;

namespace TrailRunLogger.Services.Abstractions;

public interface IStatsService
{
    Task<StatsSnapshot> GetStatsAsync(CancellationToken cancellationToken = default);
}
