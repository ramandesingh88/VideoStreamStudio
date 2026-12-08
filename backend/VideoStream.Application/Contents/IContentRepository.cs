using VideoStream.Domain.Contents;

namespace VideoStream.Application.Contents;

public interface IContentRepository
{
    Task<Content?> GetByIdAsync(
        Guid contentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Content>> GetByWorkspaceAsync(
        Guid workspaceId,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Content content,
        CancellationToken cancellationToken = default);

    void Update(Content content);
}
