using TrailRunLogger.Models;
using TrailRunLogger.Services.Abstractions;

namespace TrailRunLogger.Services.Auth;

public sealed class SessionState : ISessionState
{
    private readonly Lock _lock = new();
    private User? _currentUser;

    public User? CurrentUser
    {
        get
        {
            lock (_lock)
            {
                return _currentUser;
            }
        }
    }

    public void SetCurrentUser(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        lock (_lock)
        {
            _currentUser = user;
        }
    }

    public void ClearCurrentUser()
    {
        lock (_lock)
        {
            _currentUser = null;
        }
    }
}
