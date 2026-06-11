using TrailRunLogger.Models;

namespace TrailRunLogger.Services.Abstractions;

public interface ISessionState
{
    User? CurrentUser { get; }
    void SetCurrentUser(User user);
    void ClearCurrentUser();
}
