using VideoStream.Domain.Workspaces;

namespace VideoStream.Application.Workspaces;

public interface IWorkspaceRepository
{
    Task<Workspace?> GetByIdAsync(
        Guid workspaceId,
        CancellationToken cancellationToken = default);

    Task<Workspace?> GetPersonalWorkspaceByOwnerAsync(
        Guid ownerUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Workspace>> GetByUserAsync(
        Guid userId,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Workspace workspace,
        CancellationToken cancellationToken = default);

    void Update(Workspace workspace);
}
