namespace TrailRunLogger.Models;

public sealed class WeatherInfo
{
    public string? Condition { get; set; }
    public double? TemperatureC { get; set; }
    public double? WindKph { get; set; }
    public int? Humidity { get; set; }
    public double? PrecipitationMm { get; set; }
    public DateTime? FetchedAtUtc { get; set; }
    public string? Source { get; set; }
}
