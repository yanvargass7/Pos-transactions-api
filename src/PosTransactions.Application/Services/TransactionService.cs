using PosTransactions.Application.DTOs;
using PosTransactions.Application.Interfaces;
using PosTransactions.Domain.Enums;
using PosTransactions.Domain.Models;

namespace PosTransactions.Application.Services;

public sealed class TransactionService : ITransactionService
{
    private readonly ITransactionRepository _transactionRepository;
    private readonly IExternalPosClient _externalPosClient;

    public TransactionService(
        ITransactionRepository transactionRepository,
        IExternalPosClient externalPosClient)
    {
        _transactionRepository = transactionRepository;
        _externalPosClient = externalPosClient;
    }

    public async Task<AuthorizeTransactionResponse> AuthorizeAsync(AuthorizeTransactionRequest request, CancellationToken cancellationToken)
    {
        ValidateAuthorizeRequest(request);

        var existingTransaction = await _transactionRepository.GetByTerminalAndNsuAsync(
            request.TerminalId,
            request.Nsu,
            cancellationToken);

        if (existingTransaction is not null)
        {
            return MapToResponse(existingTransaction);
        }

        var authorized = await _externalPosClient.AuthorizeAsync(request, cancellationToken);
        if (!authorized)
        {
            throw new InvalidOperationException("External POS authorization was rejected.");
        }

        var transaction = new Transaction(request.Nsu, request.TerminalId, request.Amount);

        var createdTransaction = await _transactionRepository.AddAsync(transaction, cancellationToken);
        return MapToResponse(createdTransaction);
    }

    public async Task ConfirmAsync(ConfirmTransactionRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.TransactionId))
        {
            throw new ArgumentException("transactionId is required.");
        }

        if (!Guid.TryParse(request.TransactionId, out var transactionId))
        {
            throw new ArgumentException("transactionId must be a valid GUID.");
        }

        var transaction = await _transactionRepository.GetByTransactionIdAsync(
            transactionId,
            cancellationToken);

        if (transaction is null)
        {
            throw new KeyNotFoundException("Transaction was not found.");
        }

        if (transaction.Status == TransactionStatus.Confirmed)
        {
            return;
        }

        if (transaction.Status != TransactionStatus.Authorized)
        {
            throw new InvalidOperationException("Only authorized transactions can be confirmed.");
        }

        var confirmed = await _externalPosClient.ConfirmAsync(
            transaction.TransactionId,
            cancellationToken);

        if (!confirmed)
        {
            throw new InvalidOperationException("External POS confirmation was rejected.");
        }

        transaction.Confirm();
        await _transactionRepository.UpdateAsync(transaction, cancellationToken);
    }

    public async Task VoidAsync(VoidTransactionRequest request, CancellationToken cancellationToken)
    {
        var transaction = await ResolveTransactionForVoidAsync(request, cancellationToken);

        if (transaction is null)
        {
            throw new KeyNotFoundException("Transaction was not found.");
        }

        if (transaction.Status == TransactionStatus.Voided)
        {
            return;
        }

        var voided = await _externalPosClient.VoidAsync(
            transaction.TransactionId,
            cancellationToken);

        if (!voided)
        {
            throw new InvalidOperationException("External POS void was rejected.");
        }

        transaction.Void();
        await _transactionRepository.UpdateAsync(transaction, cancellationToken);
    }

    private async Task<Transaction?> ResolveTransactionForVoidAsync(
        VoidTransactionRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.TransactionId))
        {
            if (!Guid.TryParse(request.TransactionId, out var transactionId))
            {
                throw new ArgumentException("transactionId must be a valid GUID.");
            }

            return await _transactionRepository.GetByTransactionIdAsync(transactionId, cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(request.Nsu) || string.IsNullOrWhiteSpace(request.TerminalId))
        {
            throw new ArgumentException("When transactionId is empty, nsu and terminalId are required.");
        }

        return await _transactionRepository.GetByTerminalAndNsuAsync(
            request.TerminalId,
            request.Nsu,
            cancellationToken);
    }

    private static void ValidateAuthorizeRequest(AuthorizeTransactionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Nsu))
        {
            throw new ArgumentException("nsu is required.");
        }

        if (string.IsNullOrWhiteSpace(request.TerminalId))
        {
            throw new ArgumentException("terminalId is required.");
        }

        if (request.Amount <= 0)
        {
            throw new ArgumentException("amount must be greater than zero.");
        }
    }

    private static AuthorizeTransactionResponse MapToResponse(Transaction transaction)
    {
        return new AuthorizeTransactionResponse(
            transaction.Nsu,
            transaction.Amount,
            transaction.TerminalId,
            transaction.TransactionId);
    }
}
