using System.Security.Cryptography;
using System.Text;
using TrailRunLogger.Models;
using TrailRunLogger.Services.Abstractions;

namespace TrailRunLogger.Services.Auth;

public sealed class AuthService : IAuthService
{
    private const int SaltSize = 16;

    private readonly IJsonStorageService _storageService;
    private readonly ISessionState _sessionState;

    public AuthService(IJsonStorageService storageService, ISessionState sessionState)
    {
        _storageService = storageService;
        _sessionState = sessionState;
    }

    public async Task<User> RegisterAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        var normalizedUsername = NormalizeUsername(username);
        ValidatePassword(password);

        var saltBytes = RandomNumberGenerator.GetBytes(SaltSize);
        var passwordHash = ComputePasswordHash(password, saltBytes);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = normalizedUsername,
            PasswordHash = Convert.ToBase64String(passwordHash),
            Salt = Convert.ToBase64String(saltBytes),
            CreatedAtUtc = DateTime.UtcNow,
        };

        await _storageService.UpdateUsersAsync(users =>
        {
            if (users.Any(u => string.Equals(u.Username, normalizedUsername, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException("Username already exists.");
            }

            users.Add(user);
            return true;
        }, cancellationToken);

        _sessionState.SetCurrentUser(user);
        return user;
    }

    public async Task<User> LoginAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        var normalizedUsername = NormalizeUsername(username);
        ValidatePassword(password);

        var users = await _storageService.LoadUsersAsync(cancellationToken);
        var user = users.SingleOrDefault(u =>
            string.Equals(u.Username, normalizedUsername, StringComparison.OrdinalIgnoreCase));
        if (user is null)
        {
            throw new InvalidOperationException("Invalid username or password.");
        }

        var isValid = VerifyPassword(password, user.Salt, user.PasswordHash);
        if (!isValid)
        {
            throw new InvalidOperationException("Invalid username or password.");
        }

        _sessionState.SetCurrentUser(user);
        return user;
    }

    public Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _sessionState.ClearCurrentUser();
        return Task.CompletedTask;
    }

    public Task<User?> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_sessionState.CurrentUser);
    }

    private static string NormalizeUsername(string username)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(username);
        return username.Trim();
    }

    private static void ValidatePassword(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
    }

    private static bool VerifyPassword(string password, string saltBase64, string expectedHashBase64)
    {
        if (string.IsNullOrWhiteSpace(saltBase64) || string.IsNullOrWhiteSpace(expectedHashBase64))
        {
            throw new InvalidOperationException("Stored credentials are missing required hash data.");
        }

        var saltBytes = Convert.FromBase64String(saltBase64);
        var expectedHash = Convert.FromBase64String(expectedHashBase64);

        var actualHash = ComputePasswordHash(password, saltBytes);
        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }

    private static byte[] ComputePasswordHash(string password, byte[] saltBytes)
    {
        var passwordBytes = Encoding.UTF8.GetBytes(password);
        var data = new byte[passwordBytes.Length + saltBytes.Length];

        Buffer.BlockCopy(passwordBytes, 0, data, 0, passwordBytes.Length);
        Buffer.BlockCopy(saltBytes, 0, data, passwordBytes.Length, saltBytes.Length);

        return SHA256.HashData(data);
    }
}
