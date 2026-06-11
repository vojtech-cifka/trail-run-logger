using TrailRunLogger.Models;

namespace TrailRunLogger.Services.Abstractions;

public interface IAuthService
{
    Task<User> RegisterAsync(string username, string password, CancellationToken cancellationToken = default);
    Task<User> LoginAsync(string username, string password, CancellationToken cancellationToken = default);
    Task LogoutAsync(CancellationToken cancellationToken = default);
    Task<User?> GetCurrentUserAsync(CancellationToken cancellationToken = default);
}
