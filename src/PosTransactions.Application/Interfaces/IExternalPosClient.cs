using PosTransactions.Application.DTOs;

namespace PosTransactions.Application.Interfaces;

public interface IExternalPosClient
{
    Task<bool> AuthorizeAsync(AuthorizeTransactionRequest request, CancellationToken cancellationToken);
    Task<bool> ConfirmAsync(Guid transactionId, CancellationToken cancellationToken);
    Task<bool> VoidAsync(Guid transactionId, CancellationToken cancellationToken);
}
