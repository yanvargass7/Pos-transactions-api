using PosTransactions.Application.DTOs;
using PosTransactions.Application.Interfaces;

namespace PosTransactions.Infrastructure.ExternalServices;

public sealed class ExternalPosMockClient(IExternalCallExecutor _executor) : IExternalPosClient
{
    public Task<bool> AuthorizeAsync(AuthorizeTransactionRequest request, CancellationToken cancellationToken)
    {
        return _executor.ExecuteAsync(
            _ => Task.FromResult(true),
            cancellationToken);
    }

    public Task<bool> ConfirmAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        return _executor.ExecuteAsync(
            _ => Task.FromResult(true),
            cancellationToken);
    }

    public Task<bool> VoidAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        return _executor.ExecuteAsync(
            _ => Task.FromResult(true),
            cancellationToken);
    }
}
