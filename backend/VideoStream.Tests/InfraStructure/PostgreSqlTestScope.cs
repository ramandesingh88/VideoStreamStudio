using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using VideoStream.InfraStructure.Persistence;

namespace VideoStream.Tests.InfraStructure;

public sealed class PostgreSqlTestScope : IAsyncDisposable
{
    public VideoStreamDbContext Context { get; }
    private readonly IDbContextTransaction _transaction;

   internal PostgreSqlTestScope(
        VideoStreamDbContext context,
        IDbContextTransaction transaction)
    {
        Context = context;
        _transaction = transaction;
    }

    public async ValueTask DisposeAsync()
    {
        await _transaction.RollbackAsync();
        await _transaction.DisposeAsync();
        await Context.DisposeAsync();
    }
}
