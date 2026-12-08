using System;
using Microsoft.EntityFrameworkCore;

namespace VideoStream.Tests.InfraStructure;

public sealed class PostgreSqlDatabaseFixtureTests
{
    [Fact]
    public async Task InitializeAsync_AppliesDatabaseMigrations()
    {
        await using var fixture = new PostgreSqlDatabaseFixture();

        await fixture.InitializeAsync();

        await using var context = fixture.CreateContext();

        var pendingMigrations =
            await context.Database.GetPendingMigrationsAsync();

        Assert.Empty(pendingMigrations);
    }
}
