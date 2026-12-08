using VideoStream.Application.Common;
using VideoStream.Application.Workspaces;
using VideoStream.Application.Identity;
using VideoStream.Domain.Workspaces;
using VideoStream.Domain.Identity;
using VideoStream.Application.Workspaces.Models;
using Moq;


namespace VideoStream.Tests.Domain.Workspaces;

public sealed class WorkspaceServiceTests
{
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IWorkspaceRepository> _workspaceRepository = new();
    private readonly Mock<IWorkspaceMembershipRepository> _membershipRepository = new();
    private readonly Mock<IApplicationTransaction> _applicationTransaction = new();

    private readonly WorkspaceService _service;

    public WorkspaceServiceTests()
    {
        _service = new WorkspaceService(
            _userRepository.Object,
            _workspaceRepository.Object,
            _membershipRepository.Object,
            _applicationTransaction.Object);

        // Execute the supplied operation when the transaction is invoked.
        _applicationTransaction
            .Setup(x => x.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task>>(),
                It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>(
                (operation, cancellationToken) =>
                    operation(cancellationToken));

        _applicationTransaction
            .Setup(x => x.SaveChangesAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);
    }

    [Fact]
    public async Task CreateBusinessWorkspaceAsync_WithActiveUser_CreatesWorkspaceAndOwnerMembership()
    {
        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"user-{Guid.NewGuid():N}@example.com",
            "Test User",
            now);

        _userRepository
            .Setup(x => x.GetByIdAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var request = new CreateWorkspaceRequest(
            user.Id,
            "Test Business");

        var result = await _service.CreateBusinessWorkspaceAsync(request);

        Assert.NotNull(result);
        Assert.Equal("Test Business", result.Name);
        Assert.Equal(WorkspaceType.Business, result.Type);
        Assert.Equal(user.Id, result.OwnerUserId);
        Assert.Equal(user.Id, result.CreatedByUserId);
        Assert.NotEqual(Guid.Empty, result.WorkspaceId);

        _workspaceRepository.Verify(
            x => x.AddAsync(
                It.Is<Workspace>(w =>
                    w.Id == result.WorkspaceId &&
                    w.OwnerUserId == user.Id &&
                    w.CreatedByUserId == user.Id),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _membershipRepository.Verify(
            x => x.AddAsync(
                It.Is<WorkspaceMembership>(m =>
                    m.WorkspaceId == result.WorkspaceId &&
                    m.UserId == user.Id &&
                    m.Role == WorkspaceRole.Owner &&
                    m.Status == WorkspaceMembershipStatus.Active),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _applicationTransaction.Verify(
            x => x.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task>>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _applicationTransaction.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateBusinessWorkspaceAsync_WithNonExistingUser_ThrowsInvalidOperationException()
    {
        var userId = Guid.NewGuid();

        _userRepository
            .Setup(x => x.GetByIdAsync(
                userId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var request = new CreateWorkspaceRequest(
            userId,
            "Test Business");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBusinessWorkspaceAsync(request));

        _workspaceRepository.Verify(
            x => x.AddAsync(
                It.IsAny<Workspace>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _membershipRepository.Verify(
            x => x.AddAsync(
                It.IsAny<WorkspaceMembership>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _applicationTransaction.Verify(
            x => x.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateBusinessWorkspaceAsync_WithSuspendedUser_ThrowsInvalidOperationException()
    {
        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"user-{Guid.NewGuid():N}@example.com",
            "Test User",
            now);

        user.Suspend(now.AddMinutes(1));

        _userRepository
            .Setup(x => x.GetByIdAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var request = new CreateWorkspaceRequest(
            user.Id,
            "Test Business");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBusinessWorkspaceAsync(request));

        _workspaceRepository.Verify(
            x => x.AddAsync(
                It.IsAny<Workspace>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _applicationTransaction.Verify(
            x => x.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateBusinessWorkspaceAsync_WithInvalidWorkspaceName_ThrowsArgumentException()
    {
        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"user-{Guid.NewGuid():N}@example.com",
            "Test User",
            now);

        _userRepository
            .Setup(x => x.GetByIdAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var request = new CreateWorkspaceRequest(
            user.Id,
            " ");

        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.CreateBusinessWorkspaceAsync(request));

        _workspaceRepository.Verify(
            x => x.AddAsync(
                It.IsAny<Workspace>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _applicationTransaction.Verify(
            x => x.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateBusinessWorkspaceAsync_WhenMembershipPersistenceFails_PropagatesException()
    {
        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"user-{Guid.NewGuid():N}@example.com",
            "Test User",
            now);

        _userRepository
            .Setup(x => x.GetByIdAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _membershipRepository
            .Setup(x => x.AddAsync(
                It.IsAny<WorkspaceMembership>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException(
                "Membership persistence failed."));

        var request = new CreateWorkspaceRequest(
            user.Id,
            "Test Business");

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBusinessWorkspaceAsync(request));

        Assert.Equal("Membership persistence failed.", exception.Message);

        _workspaceRepository.Verify(
            x => x.AddAsync(
                It.IsAny<Workspace>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _membershipRepository.Verify(
            x => x.AddAsync(
                It.IsAny<WorkspaceMembership>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _applicationTransaction.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

     [Fact]
    public async Task CreateBusinessWorkspaceAsync_WithEmptyUserId_ThrowsArgumentException()
    {
        var request = new CreateWorkspaceRequest(
            Guid.Empty,
            "Test Business");

        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.CreateBusinessWorkspaceAsync(request));

        _userRepository.Verify(
            x => x.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _applicationTransaction.Verify(
            x => x.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateBusinessWorkspaceAsync_WithExistingBusinessWorkspace_CreatesAnotherWorkspace()
    {
        var user = User.Create(
            "owner@example.com",
            "Workspace Owner",
            DateTimeOffset.UtcNow);

        _userRepository
            .Setup(x => x.GetByIdAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var firstWorkspaceId = Guid.NewGuid();

        var request = new CreateWorkspaceRequest(
            user.Id,
            "Second Business");

        var result = await _service.CreateBusinessWorkspaceAsync(request);

        Assert.NotEqual(Guid.Empty, result.WorkspaceId);
        Assert.NotEqual(firstWorkspaceId, result.WorkspaceId);
        Assert.Equal("Second Business", result.Name);
        Assert.Equal(WorkspaceType.Business, result.Type);

        _workspaceRepository.Verify(
            x => x.AddAsync(
                It.Is<Workspace>(workspace =>
                    workspace.Name == "Second Business"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    //Personalworkspace
    [Fact]
    public async Task CreatePersonalWorkspaceAsync_WithActiveUser_CreatesWorkspaceAndOwnerMembership()
    {
        var user = User.Create(
            "personal@example.com",
            "Personal User",
            DateTimeOffset.UtcNow);

        _userRepository
            .Setup(x => x.GetByIdAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _workspaceRepository
            .Setup(x => x.GetPersonalWorkspaceByOwnerAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Workspace?)null);

        var result = await _service.CreatePersonalWorkspaceAsync(user.Id);

        Assert.NotEqual(Guid.Empty, result.WorkspaceId);
        Assert.Equal("Personal Workspace", result.Name);
        Assert.Equal(WorkspaceType.Personal, result.Type);
        Assert.Equal(user.Id, result.OwnerUserId);
        Assert.Equal(user.Id, result.CreatedByUserId);

        _workspaceRepository.Verify(
            x => x.AddAsync(
                It.Is<Workspace>(workspace =>
                    workspace.Type == WorkspaceType.Personal &&
                    workspace.OwnerUserId == user.Id),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _membershipRepository.Verify(
            x => x.AddAsync(
                It.Is<WorkspaceMembership>(membership =>
                    membership.WorkspaceId == result.WorkspaceId &&
                    membership.UserId == user.Id &&
                    membership.Role == WorkspaceRole.Owner &&
                    membership.Status == WorkspaceMembershipStatus.Active),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _applicationTransaction.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreatePersonalWorkspaceAsync_WithExistingWorkspace_ReturnsExistingWorkspace()
    {
        var user = User.Create(
            "personal@example.com",
            "Personal User",
            DateTimeOffset.UtcNow);

        var existingWorkspace = Workspace.CreatePersonal(
            user.Id,
            DateTimeOffset.UtcNow);

        _userRepository
            .Setup(x => x.GetByIdAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _workspaceRepository
            .Setup(x => x.GetPersonalWorkspaceByOwnerAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingWorkspace);

        var result = await _service.CreatePersonalWorkspaceAsync(user.Id);

        Assert.Equal(existingWorkspace.Id, result.WorkspaceId);
        Assert.Equal(existingWorkspace.Name, result.Name);
        Assert.Equal(WorkspaceType.Personal, result.Type);
        Assert.Equal(user.Id, result.OwnerUserId);

        _workspaceRepository.Verify(
            x => x.AddAsync(
                It.IsAny<Workspace>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _membershipRepository.Verify(
            x => x.AddAsync(
                It.IsAny<WorkspaceMembership>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _applicationTransaction.Verify(
            x => x.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreatePersonalWorkspaceAsync_WithNonExistingUser_ThrowsInvalidOperationException()
    {
        var userId = Guid.NewGuid();

        _userRepository
            .Setup(x => x.GetByIdAsync(
                userId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreatePersonalWorkspaceAsync(userId));

        _workspaceRepository.Verify(
            x => x.GetPersonalWorkspaceByOwnerAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _workspaceRepository.Verify(
            x => x.AddAsync(
                It.IsAny<Workspace>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _applicationTransaction.Verify(
            x => x.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreatePersonalWorkspaceAsync_WithSuspendedUser_ThrowsInvalidOperationException()
    {
        var user = User.Create(
            "suspended@example.com",
            "Suspended User",
            DateTimeOffset.UtcNow);

        user.Suspend(DateTimeOffset.UtcNow);

        _userRepository
            .Setup(x => x.GetByIdAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreatePersonalWorkspaceAsync(user.Id));

        _workspaceRepository.Verify(
            x => x.GetPersonalWorkspaceByOwnerAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _workspaceRepository.Verify(
            x => x.AddAsync(
                It.IsAny<Workspace>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _applicationTransaction.Verify(
            x => x.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreatePersonalWorkspaceAsync_WithEmptyUserId_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.CreatePersonalWorkspaceAsync(Guid.Empty));

        _userRepository.Verify(
            x => x.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _workspaceRepository.Verify(
            x => x.GetPersonalWorkspaceByOwnerAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _applicationTransaction.Verify(
            x => x.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreatePersonalWorkspaceAsync_WhenMembershipPersistenceFails_PropagatesException()
    {
        var user = User.Create(
            "personal@example.com",
            "Personal User",
            DateTimeOffset.UtcNow);

        _userRepository
            .Setup(x => x.GetByIdAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _workspaceRepository
            .Setup(x => x.GetPersonalWorkspaceByOwnerAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Workspace?)null);

        var exception = new InvalidOperationException(
            "Membership persistence failed.");

        _membershipRepository
            .Setup(x => x.AddAsync(
                It.IsAny<WorkspaceMembership>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(exception);

        var actualException =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _service.CreatePersonalWorkspaceAsync(user.Id));

        Assert.Equal(exception.Message, actualException.Message);

        _workspaceRepository.Verify(
            x => x.AddAsync(
                It.IsAny<Workspace>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _membershipRepository.Verify(
            x => x.AddAsync(
                It.IsAny<WorkspaceMembership>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _applicationTransaction.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
