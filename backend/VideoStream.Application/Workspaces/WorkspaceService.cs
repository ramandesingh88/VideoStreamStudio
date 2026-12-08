using VideoStream.Application.Common;
using VideoStream.Application.Identity;
using VideoStream.Application.Workspaces.Models;
using VideoStream.Domain.Workspaces;
using VideoStream.Domain.Identity;

namespace VideoStream.Application.Workspaces;

public sealed class WorkspaceService : IWorkspaceService
{
    private readonly IWorkspaceRepository _workspaceRepository;
    private readonly IApplicationTransaction _applicationTransaction;
    private readonly IWorkspaceMembershipRepository _membershipRepository;
    private readonly IUserRepository _userRepository;

    public WorkspaceService(
        IUserRepository userRepository,
        IWorkspaceRepository workspaceRepository,
        IWorkspaceMembershipRepository membershipRepository,
        IApplicationTransaction applicationTransaction)
    {
        _userRepository = userRepository;
        _workspaceRepository = workspaceRepository;
        _membershipRepository = membershipRepository;
        _applicationTransaction = applicationTransaction;
    }

    public async Task<CreateWorkspaceResponse> CreateBusinessWorkspaceAsync(
        CreateWorkspaceRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.UserId == Guid.Empty)
        {
            throw new ArgumentException(
                "User ID cannot be empty.",
                nameof(request.UserId));
        }

        var user = await _userRepository.GetByIdAsync(
            request.UserId,
            cancellationToken);

        if (user is null)
        {
            throw new InvalidOperationException(
                "The requesting user does not exist.");
        }

        if (user.Status != UserStatus.Active)
        {
            throw new InvalidOperationException(
                "Only active users can create a workspace.");
        }

        var now = DateTimeOffset.UtcNow;

        var workspace = Workspace.CreateBusiness(
            request.Name,
            user.Id,
            now);

        var ownerMembership = WorkspaceMembership.CreateOwnerMembership(
            workspace.Id,
            user.Id,
            now);

        await _applicationTransaction.ExecuteInTransactionAsync(
            async ct =>
            {
                await _workspaceRepository.AddAsync(workspace, ct);

                await _membershipRepository.AddAsync(
                    ownerMembership,
                    ct);

                await _applicationTransaction.SaveChangesAsync(ct);
            },
            cancellationToken);

        return new CreateWorkspaceResponse(
            workspace.Id,
            workspace.Name,
            workspace.Type,
            workspace.OwnerUserId,
            workspace.CreatedByUserId,
            workspace.CreatedAtUtc);
    }
    

    public async Task<CreateWorkspaceResponse> CreatePersonalWorkspaceAsync(
        Guid userId , CancellationToken cancellationToken = default)
    {
        if(userId == Guid.Empty)
        {
            throw new ArgumentException(
            "User ID cannot be empty.",
            nameof(userId));
        }
        var user = await _userRepository.GetByIdAsync(
            userId,cancellationToken);

        if (user is null)
        {
            throw new InvalidOperationException(
                "The requesting user does not exist.");
        }

        if (user.Status != UserStatus.Active)
        {
            throw new InvalidOperationException(
                "Only active users can create a personal workspace.");
        }

        var existingWorkspace =
            await _workspaceRepository.GetPersonalWorkspaceByOwnerAsync(
                userId,
                cancellationToken);

        if (existingWorkspace is not null)
        {
            return new CreateWorkspaceResponse(
                existingWorkspace.Id,
                existingWorkspace.Name,
                existingWorkspace.Type,
                existingWorkspace.OwnerUserId,
                existingWorkspace.CreatedByUserId,
                existingWorkspace.CreatedAtUtc);
        }

        var now = DateTimeOffset.UtcNow;

        var workspace = Workspace.CreatePersonal(
            userId,
            now);

        var ownerMembership = WorkspaceMembership.CreateOwnerMembership(
            workspace.Id,
            userId,
            now);

        await _applicationTransaction.ExecuteInTransactionAsync(
            async ct =>
            {
                await _workspaceRepository.AddAsync(workspace, ct);

                await _membershipRepository.AddAsync(
                    ownerMembership,
                    ct);

                await _applicationTransaction.SaveChangesAsync(ct);
            },
            cancellationToken);

        return new CreateWorkspaceResponse(
            workspace.Id,
            workspace.Name,
            workspace.Type,
            workspace.OwnerUserId,
            workspace.CreatedByUserId,
            workspace.CreatedAtUtc);
        }

}
