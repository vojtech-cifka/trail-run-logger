namespace TrailRunLogger.Models;

public sealed class StatsSnapshot
{
    public int ActivityCount { get; init; }
    public double TotalKm { get; init; }
    public int TotalElevationGainM { get; init; }
    public TimeSpan TotalDuration { get; init; }
    public double AverageDistanceKm { get; init; }
    public double AveragePaceMinutesPerKm { get; init; }
    public double KmThisWeek { get; init; }
    public double KmThisMonth { get; init; }
    public double KmThisYear { get; init; }
    public double RunKm { get; init; }
    public double HikeKm { get; init; }
    public double RaceKm { get; init; }
    public string? LongestRunName { get; init; }
    public double LongestRunKm { get; init; }
    public string? BiggestElevationName { get; init; }
    public int BiggestElevationGainM { get; init; }
    public List<StatsBucket> MonthlyKmBuckets { get; init; } = new();
    public List<StatsBucket> WeeklyKmBuckets { get; init; } = new();
}

public sealed class StatsBucket
{
    public string Label { get; init; } = string.Empty;
    public double Value { get; init; }
}
