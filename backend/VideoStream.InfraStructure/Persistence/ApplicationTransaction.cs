using VideoStream.Application.Common;

namespace VideoStream.InfraStructure.Persistence;

public sealed class ApplicationTransaction : IApplicationTransaction
{
    private readonly VideoStreamDbContext _dbContext;

    public ApplicationTransaction(VideoStreamDbContext dbContext)
    {
        _dbContext = dbContext;
    }  

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.SaveChangesAsync(cancellationToken);
    } 

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        var currentTransaction = _dbContext.Database.CurrentTransaction;

        if (currentTransaction is not null)
        {
            // A transaction is already active.
            // Use a savepoint so this operation can roll back
            // without rolling back the outer transaction.
            var savepointName = $"Operation_{Guid.NewGuid():N}";

            await currentTransaction.CreateSavepointAsync(
                savepointName,
                cancellationToken);

            try
            {
                await operation(cancellationToken);

                await currentTransaction.ReleaseSavepointAsync(
                    savepointName,
                    cancellationToken);
            }
            catch
            {
                await currentTransaction.RollbackToSavepointAsync(
                    savepointName,
                    CancellationToken.None);

                throw;
            }

            return;
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            await operation(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}
