using TrailRunLogger.Models;
using TrailRunLogger.Services.Abstractions;

namespace TrailRunLogger.Services.Tags;

public sealed class TagService : ITagService
{
    private readonly IJsonStorageService _storageService;
    private readonly ISessionState _sessionState;

    public TagService(IJsonStorageService storageService, ISessionState sessionState)
    {
        _storageService = storageService;
        _sessionState = sessionState;
    }

    public async Task<List<Tag>> GetTagsAsync(CancellationToken cancellationToken = default)
    {
        var currentUser = GetRequiredCurrentUser();
        var tags = await _storageService.LoadTagsAsync(cancellationToken);
        return tags
            .Where(t => t.UserId == currentUser.Id)
            .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<Tag> CreateTagAsync(string name, CancellationToken cancellationToken = default)
    {
        var normalizedName = NormalizeTagName(name);
        var currentUser = GetRequiredCurrentUser();

        var tag = new Tag
        {
            Id = Guid.NewGuid(),
            UserId = currentUser.Id,
            Name = normalizedName,
        };

        await _storageService.UpdateTagsAsync(tags =>
        {
            EnsureUniqueTagName(tags, currentUser.Id, normalizedName);
            tags.Add(tag);
            return true;
        }, cancellationToken);
        return tag;
    }

    public async Task<Tag> UpdateTagAsync(Guid tagId, string name, CancellationToken cancellationToken = default)
    {
        var normalizedName = NormalizeTagName(name);
        var currentUser = GetRequiredCurrentUser();

        var updatedTag = await _storageService.UpdateTagsAsync(tags =>
        {
            var index = tags.FindIndex(t => t.Id == tagId && t.UserId == currentUser.Id);
            if (index < 0)
            {
                throw new InvalidOperationException("Tag not found.");
            }

            var hasDuplicate = tags.Any(t =>
                t.Id != tagId &&
                t.UserId == currentUser.Id &&
                string.Equals(t.Name, normalizedName, StringComparison.OrdinalIgnoreCase));
            if (hasDuplicate)
            {
                throw new InvalidOperationException("Tag name already exists.");
            }

            var tag = new Tag
            {
                Id = tags[index].Id,
                UserId = tags[index].UserId,
                Name = normalizedName,
            };

            tags[index] = tag;
            return tag;
        }, cancellationToken);
        return updatedTag;
    }

    public async Task DeleteTagAsync(Guid tagId, CancellationToken cancellationToken = default)
    {
        var currentUser = GetRequiredCurrentUser();
        await _storageService.UpdateTagsAsync(tags =>
        {
            var removedCount = tags.RemoveAll(t => t.Id == tagId && t.UserId == currentUser.Id);
            if (removedCount == 0)
            {
                throw new InvalidOperationException("Tag not found.");
            }

            return true;
        }, cancellationToken);

        await _storageService.UpdateActivitiesAsync(activities =>
        {
            var hasActivityChanges = false;
            foreach (var activity in activities.Where(a => a.UserId == currentUser.Id))
            {
                if (!activity.TagIds.Remove(tagId))
                {
                    continue;
                }

                hasActivityChanges = true;
            }

            return hasActivityChanges;
        }, cancellationToken);
    }

    private static string NormalizeTagName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return name.Trim();
    }

    private static void EnsureUniqueTagName(IReadOnlyCollection<Tag> tags, Guid userId, string normalizedName)
    {
        var exists = tags.Any(t =>
            t.UserId == userId &&
            string.Equals(t.Name, normalizedName, StringComparison.OrdinalIgnoreCase));
        if (exists)
        {
            throw new InvalidOperationException("Tag name already exists.");
        }
    }

    private User GetRequiredCurrentUser() =>
        _sessionState.CurrentUser ?? throw new InvalidOperationException("User is not logged in.");
}
