
namespace VideoStream.Application.Common;

public interface IApplicationTransaction
{
    Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default);

    Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken = default); 
}
