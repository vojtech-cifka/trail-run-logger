using System.Text.Json.Serialization;
using TrailRunLogger.Models.Enums;

namespace TrailRunLogger.Models;

public sealed class Activity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public DateOnly Date { get; set; }
    public string Name { get; set; } = string.Empty;
    public ActivityType Type { get; set; }
    public double DistanceKm { get; set; }
    public int ElevationGainM { get; set; }
    public TimeSpan Duration { get; set; }
    public EffortRating EffortRating { get; set; }
    public string? Notes { get; set; }
    public List<Guid> TagIds { get; set; } = new();
    public string? LocationName { get; set; }
    public double? StartLatitude { get; set; }
    public double? StartLongitude { get; set; }
    public WeatherInfo? Weather { get; set; }

    [JsonIgnore]
    public string WeatherSummary
    {
        get
        {
            if (Weather is null)
            {
                return "Weather: n/a";
            }

            var condition = string.IsNullOrWhiteSpace(Weather.Condition) ? "unknown" : Weather.Condition;
            var temperature = Weather.TemperatureC.HasValue ? $"{Weather.TemperatureC.Value:0.#} °C" : "n/a";
            var wind = Weather.WindKph.HasValue ? $"{Weather.WindKph.Value:0.#} km/h" : "n/a";
            var precipitation = Weather.PrecipitationMm.HasValue ? $"{Weather.PrecipitationMm.Value:0.#} mm" : "n/a";

            return $"Weather: {condition}, {temperature}, wind {wind}, rain {precipitation}";
        }
    }
}
