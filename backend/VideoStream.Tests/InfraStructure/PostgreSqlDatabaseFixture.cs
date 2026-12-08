using Microsoft.EntityFrameworkCore;
using VideoStream.InfraStructure.Persistence;

namespace VideoStream.Tests.InfraStructure;

public sealed class PostgreSqlDatabaseFixture : IAsyncDisposable
{
    private readonly string _connectionString;

    public PostgreSqlDatabaseFixture()
    {
        // Initialize the PostgreSQL database connection here
        _connectionString =
            Environment.GetEnvironmentVariable(
                "ConnectionStrings__VideoStreamTestDatabase")
            ?? throw new InvalidOperationException(
                "ConnectionStrings__VideoStreamTestDatabase environment variable is not configured.");
    }

    public async Task InitializeAsync()
    {
        await using var context = CreateContext();

        await context.Database.MigrateAsync();
    }

    public VideoStreamDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<VideoStreamDbContext>()
            .UseNpgsql(_connectionString)
            .Options;

        return new VideoStreamDbContext(options);
    }

    public async Task<PostgreSqlTestScope> CreateTestScopeAsync()
    {
        var context = CreateContext();

        try
        {
            var transaction =
                await context.Database.BeginTransactionAsync();

            return new PostgreSqlTestScope(context, transaction);
        }
        catch
        {
            await context.DisposeAsync();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        // Clean up the PostgreSQL database connection here
        await ValueTask.CompletedTask;
    }
}
