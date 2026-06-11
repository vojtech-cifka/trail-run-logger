using TrailRunLogger.Models;

namespace TrailRunLogger.Services.Abstractions;

public interface IJsonStorageService : IDisposable
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
    
    Task<List<User>> LoadUsersAsync(CancellationToken cancellationToken = default);
    Task SaveUsersAsync(List<User> users, CancellationToken cancellationToken = default);
    Task<TResult> UpdateUsersAsync<TResult>(
        Func<List<User>, TResult> update,
        CancellationToken cancellationToken = default);
    
    Task<List<Activity>> LoadActivitiesAsync(CancellationToken cancellationToken = default);
    Task SaveActivitiesAsync(List<Activity> activities, CancellationToken cancellationToken = default);
    Task<TResult> UpdateActivitiesAsync<TResult>(
        Func<List<Activity>, TResult> update,
        CancellationToken cancellationToken = default);
    
    Task<List<Tag>> LoadTagsAsync(CancellationToken cancellationToken = default);
    Task SaveTagsAsync(List<Tag> tags, CancellationToken cancellationToken = default);
    Task<TResult> UpdateTagsAsync<TResult>(
        Func<List<Tag>, TResult> update,
        CancellationToken cancellationToken = default);
}
