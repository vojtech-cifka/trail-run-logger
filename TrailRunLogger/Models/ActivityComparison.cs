namespace TrailRunLogger.Models;

public sealed class ActivityComparison
{
    public Guid ActivityId { get; init; }
    public DateOnly Date { get; init; }
    public string Name { get; init; } = string.Empty;
    public double DistanceKm { get; init; }
    public int ElevationGainM { get; init; }
    public TimeSpan Duration { get; init; }
    public double PaceMinutesPerKm { get; init; }
    public double PaceDeltaMinutesPerKm { get; init; }
    public TimeSpan DurationDelta { get; init; }
    public double DistanceDeltaKm { get; init; }
    public int ElevationDeltaM { get; init; }
    public int MatchScore { get; init; }
    public string MatchReasons { get; init; } = string.Empty;
    public string Summary { get; init; } = string.Empty;
    public string Detail { get; init; } = string.Empty;
}
