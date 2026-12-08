using VideoStream.InfraStructure.Persistence.Repositories;
using VideoStream.Domain.Identity;
using Microsoft.EntityFrameworkCore;


namespace VideoStream.Tests.InfraStructure.Repositories;

public sealed class UserRepositoryTests
{
    [Fact]
    public async Task AddAsync_AndGetByIdAsync_PersistsUser()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var user = User.Create(
            $"user-{Guid.NewGuid():N}@example.com",
            "Test User",
            DateTimeOffset.UtcNow);

        var repository = new UserRepository(scope.Context);

        await repository.AddAsync(user);
        await scope.Context.SaveChangesAsync();

        var result = await repository.GetByIdAsync(user.Id);

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Id);
        Assert.Equal(user.Email, result.Email);
        Assert.Equal("Test User", result.DisplayName);
    }

    [Fact]
    public async Task GetByEmailAsync_ReturnsMatchingUser()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var user = User.Create(
            $"user-{Guid.NewGuid():N}@example.com",
            "Test User",
            DateTimeOffset.UtcNow);

        await scope.Context.Users.AddAsync(user);
        await scope.Context.SaveChangesAsync();

        var repository = new UserRepository(scope.Context);

        var result = await repository.GetByEmailAsync(
            $"  {user.Email.ToUpperInvariant()}  ");

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Id);
    }

    [Fact]
    public async Task GetByIdAsync_WithNoMatchingUser_ReturnsNull()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new UserRepository(scope.Context);

        var result = await repository.GetByIdAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByEmailAsync_WithNoMatchingUser_ReturnsNull()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new UserRepository(scope.Context);

        var result = await repository.GetByEmailAsync(
            "missing@example.com");

        Assert.Null(result);
    }

    [Fact]
    public async Task Update_PersistsUserChanges()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"user-{Guid.NewGuid():N}@example.com",
            "Original Name",
            now);

        await scope.Context.Users.AddAsync(user);
        await scope.Context.SaveChangesAsync();

        var repository = new UserRepository(scope.Context);

        var existingUser = await repository.GetByIdAsync(user.Id);

        Assert.NotNull(existingUser);

        existingUser.ChangeDisplayName(
            "Updated Name",
            now.AddMinutes(1));

        repository.Update(existingUser);

        await scope.Context.SaveChangesAsync();

        var updatedUser = await repository.GetByIdAsync(user.Id);

        Assert.NotNull(updatedUser);
        Assert.Equal("Updated Name", updatedUser.DisplayName);
        Assert.Equal(now.AddMinutes(1), updatedUser.UpdatedAtUtc);
    }

    [Fact]
    public async Task GetByIdAsync_WithEmptyUserId_ThrowsArgumentException()
    {
        var fixture = new PostgreSqlDatabaseFixture();

        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new UserRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetByIdAsync(Guid.Empty));
    }

    [Fact]
    public async Task GetByEmailAsync_WithEmptyEmail_ThrowsArgumentException()
    {
        var fixture = new PostgreSqlDatabaseFixture();

        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new UserRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetByEmailAsync(" "));
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsTrackedUser()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var user = User.Create(
            $"user-{Guid.NewGuid():N}@example.com",
            "Test User",
            DateTimeOffset.UtcNow);

        await scope.Context.Users.AddAsync(user);
        await scope.Context.SaveChangesAsync();

        var repository = new UserRepository(scope.Context);

        var result = await repository.GetByIdAsync(user.Id);

        Assert.NotNull(result);

        Assert.Equal(
            EntityState.Unchanged,
            scope.Context.Entry(result).State);
    }

    [Fact]
    public async Task GetByEmailAsync_ReturnsTrackedUser()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var user = User.Create(
            $"user-{Guid.NewGuid():N}@example.com",
            "Test User",
            DateTimeOffset.UtcNow);

        await scope.Context.Users.AddAsync(user);
        await scope.Context.SaveChangesAsync();

        var repository = new UserRepository(scope.Context);

        var result = await repository.GetByEmailAsync(user.Email);

        Assert.NotNull(result);

        Assert.Equal(
            EntityState.Unchanged,
            scope.Context.Entry(result).State);
    }
}
