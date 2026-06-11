using TrailRunLogger.Models;

namespace TrailRunLogger.Services.Abstractions;

public interface ITagService
{
    Task<List<Tag>> GetTagsAsync(CancellationToken cancellationToken = default);
    Task<Tag> CreateTagAsync(string name, CancellationToken cancellationToken = default);
    Task<Tag> UpdateTagAsync(Guid tagId, string name, CancellationToken cancellationToken = default);
    Task DeleteTagAsync(Guid tagId, CancellationToken cancellationToken = default);
}
