using System;
using VideoStream.Domain.Workspaces;

namespace VideoStream.Tests.Domain.Workspaces;

public class WorkspaceTests
{
    private static readonly DateTimeOffset CreatedAt =
        new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset UpdatedAt =
        new(2026, 1, 2, 10, 0, 0, TimeSpan.Zero);

    private static readonly Guid OwnerUserId =
        Guid.NewGuid();

    private static Workspace CreateBusinessWorkspace()
    {
        return Workspace.CreateBusiness(
            "ABC Media",
            OwnerUserId,
            CreatedAt);
    }

    [Fact]
    public void CreatePersonal_WithValidOwner_CreatesPersonalWorkspace()
    {
        // Act
        var workspace = Workspace.CreatePersonal(
            OwnerUserId,
            CreatedAt);

        // Assert
        Assert.NotEqual(Guid.Empty, workspace.Id);
        Assert.Equal("Personal Workspace", workspace.Name);
        Assert.Equal(WorkspaceType.Personal, workspace.Type);
        Assert.Equal(OwnerUserId, workspace.OwnerUserId);
        Assert.Equal(OwnerUserId, workspace.CreatedByUserId);
        Assert.True(workspace.IsActive);
        Assert.Equal(CreatedAt, workspace.CreatedAtUtc);
        Assert.Null(workspace.UpdatedAtUtc);
    }

    [Fact]
    public void CreatePersonal_WithEmptyOwnerId_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(
            () => Workspace.CreatePersonal(Guid.Empty, CreatedAt));

        Assert.Equal("ownerUserId", exception.ParamName);
    }

    [Fact]
    public void CreateBusiness_WithValidDetails_CreatesBusinessWorkspace()
    {
        // Act
        var workspace = Workspace.CreateBusiness(
            " ABC Media ",
            OwnerUserId,
            CreatedAt);

        // Assert
        Assert.NotEqual(Guid.Empty, workspace.Id);
        Assert.Equal("ABC Media", workspace.Name);
        Assert.Equal(WorkspaceType.Business, workspace.Type);
        Assert.Equal(OwnerUserId, workspace.OwnerUserId);
        Assert.Equal(OwnerUserId, workspace.CreatedByUserId);
        Assert.True(workspace.IsActive);
        Assert.Equal(CreatedAt, workspace.CreatedAtUtc);
        Assert.Null(workspace.UpdatedAtUtc);
    }

    [Fact]
    public void CreateBusiness_WithEmptyOwnerId_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(
            () => Workspace.CreateBusiness(
                "ABC Media",
                Guid.Empty,
                CreatedAt));

        Assert.Equal("ownerUserId", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("A")]
    public void CreateBusiness_WithInvalidName_ThrowsArgumentException(
        string? name)
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(
            () => Workspace.CreateBusiness(
                name!,
                OwnerUserId,
                CreatedAt));

        Assert.Equal("name", exception.ParamName);
    }

    [Fact]
    public void CreateBusiness_WithNameExceeding100Characters_ThrowsArgumentException()
    {
        // Arrange
        var name = new string('A', 101);

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(
            () => Workspace.CreateBusiness(
                name,
                OwnerUserId,
                CreatedAt));

        Assert.Equal("name", exception.ParamName);
    }

    [Fact]
    public void Rename_BusinessWorkspace_UpdatesName()
    {
        // Arrange
        var workspace = CreateBusinessWorkspace();

        // Act
        workspace.Rename("XYZ Media", UpdatedAt);

        // Assert
        Assert.Equal("XYZ Media", workspace.Name);
        Assert.Equal(UpdatedAt, workspace.UpdatedAtUtc);
    }

    [Fact]
    public void Rename_PersonalWorkspace_ThrowsInvalidOperationException()
    {
        // Arrange
        var workspace = Workspace.CreatePersonal(
            OwnerUserId,
            CreatedAt);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(
            () => workspace.Rename("My Workspace", UpdatedAt));
    }

    [Fact]
    public void Rename_WithInvalidName_ThrowsArgumentException()
    {
        // Arrange
        var workspace = CreateBusinessWorkspace();

        // Act & Assert
        Assert.Throws<ArgumentException>(
            () => workspace.Rename(" ", UpdatedAt));
    }

    [Fact]
    public void Rename_WithSameName_DoesNotUpdateTimestamp()
    {
        // Arrange
        var workspace = CreateBusinessWorkspace();

        // Act
        workspace.Rename("ABC Media", UpdatedAt);

        // Assert
        Assert.Equal("ABC Media", workspace.Name);
        Assert.Null(workspace.UpdatedAtUtc);
    }

    [Fact]
    public void Deactivate_ActiveWorkspace_SetsIsActiveToFalse()
    {
        // Arrange
        var workspace = CreateBusinessWorkspace();

        // Act
        workspace.Deactivate(UpdatedAt);

        // Assert
        Assert.False(workspace.IsActive);
        Assert.Equal(UpdatedAt, workspace.UpdatedAtUtc);
    }

    [Fact]
    public void Deactivate_AlreadyInactiveWorkspace_DoesNothing()
    {
        // Arrange
        var workspace = CreateBusinessWorkspace();
        workspace.Deactivate(UpdatedAt);

        var laterTimestamp = UpdatedAt.AddDays(1);

        // Act
        workspace.Deactivate(laterTimestamp);

        // Assert
        Assert.False(workspace.IsActive);
        Assert.Equal(UpdatedAt, workspace.UpdatedAtUtc);
    }

    [Fact]
    public void Reactivate_InactiveWorkspace_SetsIsActiveToTrue()
    {
        // Arrange
        var workspace = CreateBusinessWorkspace();
        workspace.Deactivate(UpdatedAt);

        var reactivatedAt = UpdatedAt.AddDays(1);

        // Act
        workspace.Reactivate(reactivatedAt);

        // Assert
        Assert.True(workspace.IsActive);
        Assert.Equal(reactivatedAt, workspace.UpdatedAtUtc);
    }

    [Fact]
    public void Reactivate_AlreadyActiveWorkspace_DoesNothing()
    {
        // Arrange
        var workspace = CreateBusinessWorkspace();

        // Act
        workspace.Reactivate(UpdatedAt);

        // Assert
        Assert.True(workspace.IsActive);
        Assert.Null(workspace.UpdatedAtUtc);
    }

    [Fact]
    public void Rename_InactiveWorkspace_ThrowsInvalidOperationException()
    {
        // Arrange
        var workspace = CreateBusinessWorkspace();
        workspace.Deactivate(UpdatedAt);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(
            () => workspace.Rename(
                "New Name",
                UpdatedAt.AddDays(1)));
    }

    [Fact]
    public void Rename_WithEarlierTimestamp_ThrowsArgumentException()
    {
        // Arrange
        var workspace = CreateBusinessWorkspace();
        var earlierTimestamp = CreatedAt.AddMinutes(-1);

        // Act & Assert
        Assert.Throws<ArgumentException>(
            () => workspace.Rename(
                "New Name",
                earlierTimestamp));
    }

}
