using TrailRunLogger.Models;

namespace TrailRunLogger.Services.Abstractions;

public interface IWeatherService
{
    Task<WeatherInfo?> FetchAsync(
        double latitude,
        double longitude,
        DateOnly date,
        CancellationToken cancellationToken = default);

    Task<(double Latitude, double Longitude)?> ResolveCoordinatesAsync(
        string locationName,
        CancellationToken cancellationToken = default);
}
