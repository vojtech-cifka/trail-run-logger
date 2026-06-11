using TrailRunLogger.Models;

namespace TrailRunLogger.Services.Abstractions;

public interface IActivityComparisonService
{
    Task<List<ActivityComparison>> GetSimilarActivitiesAsync(
        Guid activityId,
        int maxResults = 5,
        CancellationToken cancellationToken = default);
}
