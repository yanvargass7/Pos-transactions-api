namespace PosTransactions.Application.Interfaces
{
    public interface IExternalCallExecutor
    {
        Task<T> ExecuteAsync<T>(
            Func<CancellationToken, Task<T>> operation,
            CancellationToken cancellationToken);
    }
}
