using VideoStream.Domain.Workspaces;
using Microsoft.EntityFrameworkCore;
using VideoStream.Application.Workspaces;

namespace VideoStream.InfraStructure.Persistence.Repositories;

public sealed class WorkspaceMembershipRepository : IWorkspaceMembershipRepository
{
    private readonly VideoStreamDbContext _dbContext;

    public WorkspaceMembershipRepository(
        VideoStreamDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<WorkspaceMembership?> GetByIdAsync(
        Guid membershipId,
        CancellationToken cancellationToken = default)
    {
        if (membershipId == Guid.Empty)
            throw new ArgumentException(
                "Membership ID cannot be empty.",
                nameof(membershipId));

        return await _dbContext.WorkspaceMemberships
            .FirstOrDefaultAsync(
                membership => membership.Id == membershipId,
                cancellationToken);
    }

    public async Task<WorkspaceMembership?> GetByWorkspaceAndUserAsync(
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (workspaceId == Guid.Empty)
            throw new ArgumentException(
                "Workspace ID cannot be empty.",
                nameof(workspaceId));

        if (userId == Guid.Empty)
            throw new ArgumentException(
                "User ID cannot be empty.",
                nameof(userId));

        return await _dbContext.WorkspaceMemberships
            .FirstOrDefaultAsync(
                membership =>
                    membership.WorkspaceId == workspaceId &&
                    membership.UserId == userId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<WorkspaceMembership>> GetByWorkspaceAsync(
        Guid workspaceId,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        if (workspaceId == Guid.Empty)
            throw new ArgumentException(
                "Workspace ID cannot be empty.",
                nameof(workspaceId));

        if (skip < 0)
            throw new ArgumentOutOfRangeException(nameof(skip));

        if (take <= 0)
            throw new ArgumentOutOfRangeException(nameof(take));

        return await _dbContext.WorkspaceMemberships
            .AsNoTracking()
            .Where(membership => membership.WorkspaceId == workspaceId)
            .OrderByDescending(membership => membership.CreatedAtUtc)
            .ThenBy(membership => membership.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WorkspaceMembership>> GetByUserAsync(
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

        return await _dbContext.WorkspaceMemberships
            .AsNoTracking()
            .Where(membership => membership.UserId == userId)
            .OrderByDescending(membership => membership.CreatedAtUtc)
            .ThenBy(membership => membership.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        WorkspaceMembership membership,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(membership);

        await _dbContext.WorkspaceMemberships.AddAsync(
            membership,
            cancellationToken);
    }

    public void Update(WorkspaceMembership membership)
    {
        ArgumentNullException.ThrowIfNull(membership);

        _dbContext.WorkspaceMemberships.Update(membership);
    }
}
