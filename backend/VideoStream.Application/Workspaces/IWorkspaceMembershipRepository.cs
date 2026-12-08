using VideoStream.Domain.Workspaces;

namespace VideoStream.Application.Workspaces;

public interface IWorkspaceMembershipRepository
{
    Task<WorkspaceMembership?> GetByIdAsync(
        Guid membershipId,
        CancellationToken cancellationToken = default);

    Task<WorkspaceMembership?> GetByWorkspaceAndUserAsync(
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WorkspaceMembership>> GetByWorkspaceAsync(
        Guid workspaceId,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WorkspaceMembership>> GetByUserAsync(
        Guid userId,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        WorkspaceMembership membership,
        CancellationToken cancellationToken = default);

    void Update(WorkspaceMembership membership);
}
