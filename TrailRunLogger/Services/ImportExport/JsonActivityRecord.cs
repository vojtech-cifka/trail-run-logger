using TrailRunLogger.Models;
using TrailRunLogger.Models.Enums;

namespace TrailRunLogger.Services.ImportExport;

public sealed class JsonActivityRecord
{
    public DateOnly Date { get; set; }
    public string Name { get; set; } = string.Empty;
    public ActivityType Type { get; set; }
    public double DistanceKm { get; set; }
    public int ElevationGainM { get; set; }
    public int DurationMinutes { get; set; }
    public EffortRating EffortRating { get; set; }
    public string? Notes { get; set; }
    public List<string> Tags { get; set; } = new();
    public string? LocationName { get; set; }
    public double? StartLatitude { get; set; }
    public double? StartLongitude { get; set; }
    public WeatherInfo? Weather { get; set; }
}
