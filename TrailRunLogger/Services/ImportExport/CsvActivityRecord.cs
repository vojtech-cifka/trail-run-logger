namespace TrailRunLogger.Services.ImportExport;

public sealed class CsvActivityRecord
{
    public string Date { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public double DistanceKm { get; set; }
    public int ElevationGainM { get; set; }
    public int DurationMinutes { get; set; }
    public string EffortRating { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string? Tags { get; set; }
}
