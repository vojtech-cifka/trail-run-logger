using System.Globalization;
using System.Text.Json;
using TrailRunLogger.Models;
using TrailRunLogger.Services.Abstractions;

namespace TrailRunLogger.Services.Weather;

public sealed class WeatherService : IWeatherService
{
    private static readonly IReadOnlyDictionary<int, string> WeatherCodeDescriptions = new Dictionary<int, string>
    {
        [0] = "Clear sky",
        [1] = "Mainly clear",
        [2] = "Partly cloudy",
        [3] = "Overcast",
        [45] = "Fog",
        [48] = "Depositing rime fog",
        [51] = "Light drizzle",
        [53] = "Moderate drizzle",
        [55] = "Dense drizzle",
        [61] = "Slight rain",
        [63] = "Moderate rain",
        [65] = "Heavy rain",
        [71] = "Slight snow fall",
        [73] = "Moderate snow fall",
        [75] = "Heavy snow fall",
        [80] = "Rain showers",
        [81] = "Heavy rain showers",
        [82] = "Violent rain showers",
        [95] = "Thunderstorm",
        [96] = "Thunderstorm with hail",
        [99] = "Heavy thunderstorm with hail",
    };

    private readonly HttpClient _httpClient;

    public WeatherService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<WeatherInfo?> FetchAsync(
        double latitude,
        double longitude,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        var dateText = date.ToString("yyyy-MM-dd");
        var latitudeText = latitude.ToString(CultureInfo.InvariantCulture);
        var longitudeText = longitude.ToString(CultureInfo.InvariantCulture);

        var archiveUrl =
            $"https://archive-api.open-meteo.com/v1/archive?latitude={latitudeText}&longitude={longitudeText}" +
            $"&start_date={dateText}&end_date={dateText}" +
            "&daily=weather_code,temperature_2m_mean,wind_speed_10m_max,precipitation_sum";

        var info = await TryFetchFromUrlAsync(archiveUrl, cancellationToken);
        if (info is not null)
        {
            return info;
        }

        var forecastUrl =
            $"https://api.open-meteo.com/v1/forecast?latitude={latitudeText}&longitude={longitudeText}" +
            $"&start_date={dateText}&end_date={dateText}" +
            "&daily=weather_code,temperature_2m_mean,wind_speed_10m_max,precipitation_sum";

        return await TryFetchFromUrlAsync(forecastUrl, cancellationToken);
    }

    public async Task<(double Latitude, double Longitude)?> ResolveCoordinatesAsync(
        string locationName,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(locationName);

        var url =
            "https://geocoding-api.open-meteo.com/v1/search?count=1&language=en&format=json&name=" +
            Uri.EscapeDataString(locationName.Trim());

        using var response = await _httpClient.GetAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        if (!document.RootElement.TryGetProperty("results", out var results) ||
            results.ValueKind != JsonValueKind.Array ||
            results.GetArrayLength() == 0)
        {
            return null;
        }

        var firstResult = results[0];
        if (!firstResult.TryGetProperty("latitude", out var latitudeElement) ||
            !firstResult.TryGetProperty("longitude", out var longitudeElement) ||
            !latitudeElement.TryGetDouble(out var latitude) ||
            !longitudeElement.TryGetDouble(out var longitude))
        {
            return null;
        }

        return (latitude, longitude);
    }

    private async Task<WeatherInfo?> TryFetchFromUrlAsync(string url, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        if (!document.RootElement.TryGetProperty("daily", out var daily))
        {
            return null;
        }

        var weatherCode = GetFirstDailyInt(daily, "weather_code");
        var temperature = GetFirstDailyDouble(daily, "temperature_2m_mean");
        var windKph = GetFirstDailyDouble(daily, "wind_speed_10m_max");
        var precipitation = GetFirstDailyDouble(daily, "precipitation_sum");

        return new WeatherInfo
        {
            Condition = weatherCode.HasValue && WeatherCodeDescriptions.TryGetValue(weatherCode.Value, out var description)
                ? description
                : null,
            TemperatureC = temperature,
            WindKph = windKph,
            PrecipitationMm = precipitation,
            FetchedAtUtc = DateTime.UtcNow,
            Source = "Open-Meteo",
        };
    }

    private static int? GetFirstDailyInt(JsonElement daily, string propertyName)
    {
        if (!daily.TryGetProperty(propertyName, out var array) || array.ValueKind != JsonValueKind.Array || array.GetArrayLength() == 0)
        {
            return null;
        }

        return array[0].TryGetInt32(out var value) ? value : null;
    }

    private static double? GetFirstDailyDouble(JsonElement daily, string propertyName)
    {
        if (!daily.TryGetProperty(propertyName, out var array) || array.ValueKind != JsonValueKind.Array || array.GetArrayLength() == 0)
        {
            return null;
        }

        return array[0].TryGetDouble(out var value) ? value : null;
    }
}
