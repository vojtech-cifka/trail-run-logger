using TrailRunLogger.Models;
using TrailRunLogger.Models.Enums;
using TrailRunLogger.Services.Abstractions;

namespace TrailRunLogger.Services.Stats;

public sealed class StatsService : IStatsService
{
    private readonly IJsonStorageService _storageService;
    private readonly ISessionState _sessionState;

    public StatsService(IJsonStorageService storageService, ISessionState sessionState)
    {
        _storageService = storageService;
        _sessionState = sessionState;
    }

    public async Task<StatsSnapshot> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var currentUser = _sessionState.CurrentUser ?? throw new InvalidOperationException("User is not logged in.");
        var activities = (await _storageService.LoadActivitiesAsync(cancellationToken))
            .Where(a => a.UserId == currentUser.Id)
            .ToList();

        var today = DateOnly.FromDateTime(DateTime.Today);
        var weekStart = GetWeekStart(today);

        var longestRun = activities
            .Where(a => a.Type == ActivityType.Run)
            .OrderByDescending(a => a.DistanceKm)
            .FirstOrDefault();

        var biggestElevation = activities
            .OrderByDescending(a => a.ElevationGainM)
            .FirstOrDefault();

        var totalKm = activities.Sum(a => a.DistanceKm);
        var totalDuration = TimeSpan.FromTicks(activities.Sum(a => a.Duration.Ticks));
        var activityCount = activities.Count;

        return new StatsSnapshot
        {
            ActivityCount = activityCount,
            TotalKm = totalKm,
            TotalElevationGainM = activities.Sum(a => a.ElevationGainM),
            TotalDuration = totalDuration,
            AverageDistanceKm = activityCount == 0 ? 0 : totalKm / activityCount,
            AveragePaceMinutesPerKm = totalKm <= 0 ? 0 : totalDuration.TotalMinutes / totalKm,
            KmThisWeek = activities.Where(a => a.Date >= weekStart && a.Date <= today).Sum(a => a.DistanceKm),
            KmThisMonth = activities.Where(a => a.Date.Year == today.Year && a.Date.Month == today.Month).Sum(a => a.DistanceKm),
            KmThisYear = activities.Where(a => a.Date.Year == today.Year).Sum(a => a.DistanceKm),
            RunKm = activities.Where(a => a.Type == ActivityType.Run).Sum(a => a.DistanceKm),
            HikeKm = activities.Where(a => a.Type == ActivityType.Hike).Sum(a => a.DistanceKm),
            RaceKm = activities.Where(a => a.Type == ActivityType.Race).Sum(a => a.DistanceKm),
            LongestRunName = longestRun?.Name,
            LongestRunKm = longestRun?.DistanceKm ?? 0,
            BiggestElevationName = biggestElevation?.Name,
            BiggestElevationGainM = biggestElevation?.ElevationGainM ?? 0,
            MonthlyKmBuckets = BuildMonthlyBuckets(activities, today),
            WeeklyKmBuckets = BuildWeeklyBuckets(activities, weekStart),
        };
    }

    private static DateOnly GetWeekStart(DateOnly date)
    {
        var dayOffset = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-dayOffset);
    }

    private static List<StatsBucket> BuildMonthlyBuckets(IEnumerable<Activity> activities, DateOnly today)
    {
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var buckets = new List<StatsBucket>(12);

        for (var i = 11; i >= 0; i--)
        {
            var bucketMonth = monthStart.AddMonths(-i);
            var value = activities
                .Where(a => a.Date.Year == bucketMonth.Year && a.Date.Month == bucketMonth.Month)
                .Sum(a => a.DistanceKm);

            buckets.Add(new StatsBucket
            {
                Label = bucketMonth.ToString("MMM yy"),
                Value = value,
            });
        }

        return buckets;
    }

    private static List<StatsBucket> BuildWeeklyBuckets(IEnumerable<Activity> activities, DateOnly weekStart)
    {
        var buckets = new List<StatsBucket>(12);

        for (var i = 11; i >= 0; i--)
        {
            var bucketStart = weekStart.AddDays(-7 * i);
            var bucketEnd = bucketStart.AddDays(6);
            var value = activities
                .Where(a => a.Date >= bucketStart && a.Date <= bucketEnd)
                .Sum(a => a.DistanceKm);

            buckets.Add(new StatsBucket
            {
                Label = bucketStart.ToString("dd MMM"),
                Value = value,
            });
        }

        return buckets;
    }
}
