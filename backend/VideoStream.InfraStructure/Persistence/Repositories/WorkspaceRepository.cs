using VideoStream.Application.Workspaces;
using VideoStream.Domain.Workspaces;
using Microsoft.EntityFrameworkCore;     

namespace VideoStream.InfraStructure.Persistence.Repositories;

public sealed class WorkspaceRepository : IWorkspaceRepository
{
    private readonly VideoStreamDbContext _dbContext;

    public WorkspaceRepository(VideoStreamDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Workspace?> GetByIdAsync(
        Guid workspaceId,
        CancellationToken cancellationToken = default)
    {
         if (workspaceId == Guid.Empty)
            throw new ArgumentException(
                "Workspace ID cannot be empty.",
                nameof(workspaceId));

        return await _dbContext.Workspaces
            .FirstOrDefaultAsync(
                workspace => workspace.Id == workspaceId,
                cancellationToken);
    }

    public async Task<Workspace?> GetPersonalWorkspaceByOwnerAsync(
        Guid ownerUserId,
        CancellationToken cancellationToken = default)
    {
        if (ownerUserId == Guid.Empty)
            throw new ArgumentException(
                "Owner user ID cannot be empty.",
                nameof(ownerUserId));

        return await _dbContext.Workspaces
            .FirstOrDefaultAsync(
                workspace =>
                    workspace.OwnerUserId == ownerUserId &&
                    workspace.Type == WorkspaceType.Personal,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Workspace>> GetByUserAsync(
        Guid userId,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException(
                "User ID cannot be empty.",
                nameof(userId));

        if (skip < 0)
            throw new ArgumentOutOfRangeException(nameof(skip));

        if (take <= 0)
            throw new ArgumentOutOfRangeException(nameof(take));

        var query =
            from membership in _dbContext.WorkspaceMemberships
            join workspace in _dbContext.Workspaces
                on membership.WorkspaceId equals workspace.Id
            where membership.UserId == userId &&
                  membership.Status == WorkspaceMembershipStatus.Active &&
                  workspace.IsActive
            select workspace;

        return await query
            .AsNoTracking()
            .OrderByDescending(workspace => workspace.CreatedAtUtc)
            .ThenBy(workspace => workspace.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
    public async Task AddAsync(
        Workspace workspace,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workspace);

        await _dbContext.Workspaces.AddAsync(
            workspace,
            cancellationToken);
    }

    public void Update(Workspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);

        _dbContext.Workspaces.Update(workspace);
    }
}
