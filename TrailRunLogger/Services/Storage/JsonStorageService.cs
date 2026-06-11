using System.Text.Json;
using TrailRunLogger.Models;
using TrailRunLogger.Services.Abstractions;

namespace TrailRunLogger.Services.Storage;

public sealed class JsonStorageService : IJsonStorageService
{
    private const string UserFileName = "users.json";
    private const string ActivitiesFileName = "activities.json";
    private const string TagFileName = "tags.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };
    
    private readonly string _basePath;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private readonly SemaphoreSlim _usersLock = new(1, 1);
    private readonly SemaphoreSlim _activitiesLock = new(1, 1);
    private readonly SemaphoreSlim _tagsLock = new(1, 1);
    private bool _isInitialized;
    private bool _isDisposed;

    public JsonStorageService()
    {
        _basePath = FileSystem.AppDataDirectory;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        await EnsureInitializedAsync(cancellationToken);
    }

    public async Task<List<User>> LoadUsersAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        await EnsureInitializedAsync(cancellationToken);
        return await ReadListAsync<User>(GetPath(UserFileName), _usersLock, cancellationToken);
    }

    public async Task SaveUsersAsync(List<User> users, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        await EnsureInitializedAsync(cancellationToken);
        await WriteListAsync(GetPath(UserFileName), users, _usersLock, cancellationToken);
    }

    public async Task<TResult> UpdateUsersAsync<TResult>(
        Func<List<User>, TResult> update,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        await EnsureInitializedAsync(cancellationToken);
        return await UpdateListAsync(GetPath(UserFileName), _usersLock, update, cancellationToken);
    }

    public async Task<List<Activity>> LoadActivitiesAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        await EnsureInitializedAsync(cancellationToken);
        return await ReadListAsync<Activity>(GetPath(ActivitiesFileName), _activitiesLock, cancellationToken);
    }

    public async Task SaveActivitiesAsync(List<Activity> activities, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        await EnsureInitializedAsync(cancellationToken);
        await WriteListAsync(GetPath(ActivitiesFileName), activities, _activitiesLock, cancellationToken);
    }

    public async Task<TResult> UpdateActivitiesAsync<TResult>(
        Func<List<Activity>, TResult> update,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        await EnsureInitializedAsync(cancellationToken);
        return await UpdateListAsync(GetPath(ActivitiesFileName), _activitiesLock, update, cancellationToken);
    }

    public async Task<List<Tag>> LoadTagsAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        await EnsureInitializedAsync(cancellationToken);
        return await ReadListAsync<Tag>(GetPath(TagFileName), _tagsLock, cancellationToken);
    }

    public async Task SaveTagsAsync(List<Tag> tags, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        await EnsureInitializedAsync(cancellationToken);
        await WriteListAsync(GetPath(TagFileName), tags, _tagsLock, cancellationToken);
    }

    public async Task<TResult> UpdateTagsAsync<TResult>(
        Func<List<Tag>, TResult> update,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        await EnsureInitializedAsync(cancellationToken);
        return await UpdateListAsync(GetPath(TagFileName), _tagsLock, update, cancellationToken);
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _initLock.Dispose();
        _usersLock.Dispose();
        _activitiesLock.Dispose();
        _tagsLock.Dispose();
        _isDisposed = true;
    }

    private string GetPath(string fileName) => Path.Combine(_basePath, fileName);

    private async Task EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (_isInitialized)
        {
            return;
        }

        await _initLock.WaitAsync(cancellationToken);
        try
        {
            if (_isInitialized)
            {
                return;
            }

            Directory.CreateDirectory(_basePath);
            await EnsureFileExistsAsync<User>(GetPath(UserFileName), cancellationToken);
            await EnsureFileExistsAsync<Activity>(GetPath(ActivitiesFileName), cancellationToken);
            await EnsureFileExistsAsync<Tag>(GetPath(TagFileName), cancellationToken);
            _isInitialized = true;
        }
        finally
        {
            _initLock.Release();
        }
    }

    private static async Task EnsureFileExistsAsync<T>(string path, CancellationToken cancellationToken)
    {
        if (File.Exists(path))
        {
            return;
        }

        await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        await JsonSerializer.SerializeAsync(stream, new List<T>(), JsonOptions, cancellationToken);
    }

    private static async Task<List<T>> ReadListAsync<T>(string path, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        if (stream.Length == 0)
        {
            return new List<T>();
        }

        var result = await JsonSerializer.DeserializeAsync<List<T>>(stream, JsonOptions, cancellationToken);
        return result ?? new List<T>();
    }

    private static async Task<List<T>> ReadListAsync<T>(
        string path,
        SemaphoreSlim fileLock,
        CancellationToken cancellationToken)
    {
        await fileLock.WaitAsync(cancellationToken);
        try
        {
            return await ReadListAsync<T>(path, cancellationToken);
        }
        finally
        {
            fileLock.Release();
        }
    }

    private static async Task WriteListAsync<T>(
        string path,
        List<T> data,
        SemaphoreSlim fileLock,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(data);

        await fileLock.WaitAsync(cancellationToken);
        try
        {
            await WriteListWithoutLockAsync(path, data, cancellationToken);
        }
        finally
        {
            fileLock.Release();
        }
    }

    private static async Task<TResult> UpdateListAsync<T, TResult>(
        string path,
        SemaphoreSlim fileLock,
        Func<List<T>, TResult> update,
        CancellationToken cancellationToken)
    {
        await fileLock.WaitAsync(cancellationToken);
        try
        {
            var data = await ReadListAsync<T>(path, cancellationToken);
            var result = update(data);
            await WriteListWithoutLockAsync(path, data, cancellationToken);
            return result;
        }
        finally
        {
            fileLock.Release();
        }
    }

    private static async Task WriteListWithoutLockAsync<T>(
        string path,
        List<T> data,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(path)
            ?? throw new InvalidOperationException("Storage path does not have a directory.");
        var tempPath = Path.Combine(directory, $"{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");

        try
        {
            await using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await JsonSerializer.SerializeAsync(stream, data, JsonOptions, cancellationToken);
            }

            File.Move(tempPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }
}
