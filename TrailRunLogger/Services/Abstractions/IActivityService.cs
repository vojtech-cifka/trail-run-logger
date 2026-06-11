using TrailRunLogger.Models;
using TrailRunLogger.Models.Enums;

namespace TrailRunLogger.Services.Abstractions;

public interface IActivityService
{
    Task<List<Activity>> GetActivitiesAsync(
        int? year = null,
        int? month = null,
        ActivityType? type = null,
        Guid? tagId = null,
        CancellationToken cancellationToken = default);

    Task<Activity?> GetActivityByIdAsync(Guid activityId, CancellationToken cancellationToken = default);
    Task<Activity> CreateActivityAsync(Activity activity, CancellationToken cancellationToken = default);
    Task<Activity> UpdateActivityAsync(Activity activity, CancellationToken cancellationToken = default);
    Task DeleteActivityAsync(Guid activityId, CancellationToken cancellationToken = default);
}
