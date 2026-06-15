using Microsoft.EntityFrameworkCore;
using PosTransactions.Application.Interfaces;
using PosTransactions.Domain.Models;
using PosTransactions.Infrastructure.Persistence;

namespace PosTransactions.Infrastructure.Repositories;

public sealed class TransactionRepository(PosTransactionsDbContext _dbContext) : ITransactionRepository
{
    public Task<Transaction?> GetByTransactionIdAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        return _dbContext.Transactions
            .AsNoTracking()
            .FirstOrDefaultAsync(transaction => transaction.TransactionId == transactionId, cancellationToken);
    }

    public Task<Transaction?> GetByTerminalAndNsuAsync(string terminalId, string nsu, CancellationToken cancellationToken)
    {
        return _dbContext.Transactions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                transaction => transaction.TerminalId == terminalId && transaction.Nsu == nsu,
                cancellationToken);
    }

    public async Task<Transaction> AddAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.Transactions.AddAsync(transaction, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return transaction;
        }
        catch (DbUpdateException)
        {
            _dbContext.ChangeTracker.Clear();

            var existingTransaction = await GetByTerminalAndNsuAsync(
                transaction.TerminalId,
                transaction.Nsu,
                cancellationToken);

            if (existingTransaction is null)
            {
                throw;
            }

            return existingTransaction;
        }
    }

    public async Task UpdateAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        _dbContext.Transactions.Update(transaction);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
