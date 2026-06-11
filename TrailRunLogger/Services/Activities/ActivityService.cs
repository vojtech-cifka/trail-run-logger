using Microsoft.Extensions.Logging;
using TrailRunLogger.Models;
using TrailRunLogger.Models.Enums;
using TrailRunLogger.Services.Abstractions;

namespace TrailRunLogger.Services.Activities;

public sealed class ActivityService : IActivityService
{
    private readonly IJsonStorageService _storageService;
    private readonly ISessionState _sessionState;
    private readonly IWeatherService _weatherService;
    private readonly ILogger<ActivityService> _logger;

    public ActivityService(
        IJsonStorageService storageService,
        ISessionState sessionState,
        IWeatherService weatherService,
        ILogger<ActivityService> logger)
    {
        _storageService = storageService;
        _sessionState = sessionState;
        _weatherService = weatherService;
        _logger = logger;
    }

    public async Task<List<Activity>> GetActivitiesAsync(
        int? year = null,
        int? month = null,
        ActivityType? type = null,
        Guid? tagId = null,
        CancellationToken cancellationToken = default)
    {
        var currentUser = GetRequiredCurrentUser();
        var activities = await _storageService.LoadActivitiesAsync(cancellationToken);

        return activities
            .Where(a => a.UserId == currentUser.Id)
            .Where(a => !year.HasValue || a.Date.Year == year.Value)
            .Where(a => !month.HasValue || a.Date.Month == month.Value)
            .Where(a => !type.HasValue || a.Type == type.Value)
            .Where(a => !tagId.HasValue || a.TagIds.Contains(tagId.Value))
            .OrderByDescending(a => a.Date)
            .ToList();
    }

    public async Task<Activity?> GetActivityByIdAsync(Guid activityId, CancellationToken cancellationToken = default)
    {
        var currentUser = GetRequiredCurrentUser();
        var activities = await _storageService.LoadActivitiesAsync(cancellationToken);
        return activities.SingleOrDefault(a => a.Id == activityId && a.UserId == currentUser.Id);
    }

    public async Task<Activity> CreateActivityAsync(Activity activity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(activity);

        var currentUser = GetRequiredCurrentUser();
        var createdActivity = new Activity
        {
            Id = activity.Id == Guid.Empty ? Guid.NewGuid() : activity.Id,
            UserId = currentUser.Id,
            Date = activity.Date,
            Name = activity.Name,
            Type = activity.Type,
            DistanceKm = activity.DistanceKm,
            ElevationGainM = activity.ElevationGainM,
            Duration = activity.Duration,
            EffortRating = activity.EffortRating,
            Notes = activity.Notes,
            TagIds = activity.TagIds.ToList(),
            LocationName = activity.LocationName,
            StartLatitude = activity.StartLatitude,
            StartLongitude = activity.StartLongitude,
            Weather = activity.Weather,
        };
        await TryFillWeatherAsync(createdActivity, cancellationToken);

        await _storageService.UpdateActivitiesAsync(activities =>
        {
            activities.Add(createdActivity);
            return true;
        }, cancellationToken);
        return createdActivity;
    }

    public async Task<Activity> UpdateActivityAsync(Activity activity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(activity);
        if (activity.Id == Guid.Empty)
        {
            throw new ArgumentException("Activity id is required.", nameof(activity));
        }

        var currentUser = GetRequiredCurrentUser();
        var updatedActivity = new Activity
        {
            Id = activity.Id,
            UserId = currentUser.Id,
            Date = activity.Date,
            Name = activity.Name,
            Type = activity.Type,
            DistanceKm = activity.DistanceKm,
            ElevationGainM = activity.ElevationGainM,
            Duration = activity.Duration,
            EffortRating = activity.EffortRating,
            Notes = activity.Notes,
            TagIds = activity.TagIds.ToList(),
            LocationName = activity.LocationName,
            StartLatitude = activity.StartLatitude,
            StartLongitude = activity.StartLongitude,
            Weather = activity.Weather,
        };
        await TryFillWeatherAsync(updatedActivity, cancellationToken);

        await _storageService.UpdateActivitiesAsync(activities =>
        {
            var index = activities.FindIndex(a => a.Id == activity.Id && a.UserId == currentUser.Id);
            if (index < 0)
            {
                throw new InvalidOperationException("Activity not found.");
            }

            activities[index] = updatedActivity;
            return true;
        }, cancellationToken);
        return updatedActivity;
    }

    public async Task DeleteActivityAsync(Guid activityId, CancellationToken cancellationToken = default)
    {
        var currentUser = GetRequiredCurrentUser();
        await _storageService.UpdateActivitiesAsync(activities =>
        {
            var removedCount = activities.RemoveAll(a => a.Id == activityId && a.UserId == currentUser.Id);
            if (removedCount == 0)
            {
                throw new InvalidOperationException("Activity not found.");
            }

            return true;
        }, cancellationToken);
    }

    private User GetRequiredCurrentUser() =>
        _sessionState.CurrentUser ?? throw new InvalidOperationException("User is not logged in.");

    private async Task TryFillWeatherAsync(Activity activity, CancellationToken cancellationToken)
    {
        try
        {
            if ((!activity.StartLatitude.HasValue || !activity.StartLongitude.HasValue) &&
                !string.IsNullOrWhiteSpace(activity.LocationName))
            {
                var resolvedCoordinates = await _weatherService.ResolveCoordinatesAsync(
                    activity.LocationName,
                    cancellationToken);
                if (resolvedCoordinates.HasValue)
                {
                    activity.StartLatitude = resolvedCoordinates.Value.Latitude;
                    activity.StartLongitude = resolvedCoordinates.Value.Longitude;
                }
            }

            if (!activity.StartLatitude.HasValue || !activity.StartLongitude.HasValue)
            {
                return;
            }

            activity.Weather = await _weatherService.FetchAsync(
                activity.StartLatitude.Value,
                activity.StartLongitude.Value,
                activity.Date,
                cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Weather lookup failed for activity '{ActivityName}'.", activity.Name);
        }
    }
}
