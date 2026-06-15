using PosTransactions.Domain.Models;

namespace PosTransactions.Application.Interfaces;

public interface ITransactionRepository
{
    Task<Transaction?> GetByTransactionIdAsync(Guid transactionId, CancellationToken cancellationToken);
    Task<Transaction?> GetByTerminalAndNsuAsync(string terminalId, string nsu, CancellationToken cancellationToken);
    Task<Transaction> AddAsync(Transaction transaction, CancellationToken cancellationToken);
    Task UpdateAsync(Transaction transaction, CancellationToken cancellationToken);
}
