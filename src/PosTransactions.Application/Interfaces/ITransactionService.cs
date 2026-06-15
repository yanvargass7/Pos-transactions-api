using PosTransactions.Application.DTOs;

namespace PosTransactions.Application.Interfaces;

public interface ITransactionService
{
    Task<AuthorizeTransactionResponse> AuthorizeAsync(AuthorizeTransactionRequest request, CancellationToken cancellationToken);
    Task ConfirmAsync(ConfirmTransactionRequest request, CancellationToken cancellationToken);
    Task VoidAsync(VoidTransactionRequest request, CancellationToken cancellationToken);
}
