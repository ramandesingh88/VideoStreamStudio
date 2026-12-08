using VideoStream.Domain.Identity;
using VideoStream.InfraStructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace VideoStream.Tests.InfraStructure;

public class ApplicationTransactionTests
{
    [Fact]
    public async Task ExecuteInTransactionAsync_WhenOperationFails_RollsBackChanges()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var transaction = new ApplicationTransaction(scope.Context);

        var user = User.Create(
            $"user-{Guid.NewGuid():N}@example.com",
            "Transaction Test User",
            DateTimeOffset.UtcNow);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => transaction.ExecuteInTransactionAsync(async ct =>
            {
                await scope.Context.Users.AddAsync(user, ct);
                await transaction.SaveChangesAsync(ct);

                throw new InvalidOperationException(
                    "Simulated transaction failure.");
            }));

        var persistedUser = await scope.Context.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == user.Id);

        Assert.Null(persistedUser);
    }
}
