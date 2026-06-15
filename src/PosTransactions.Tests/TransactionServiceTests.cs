using PosTransactions.Application.DTOs;
using PosTransactions.Application.Interfaces;
using PosTransactions.Application.Services;
using PosTransactions.Domain.Enums;
using PosTransactions.Domain.Models;

namespace PosTransactions.Tests;

public sealed class TransactionServiceTests
{
    [Fact]
    public async Task Authorize_WhenTransactionExists_ShouldReturnExisting()
    {
        var existingTransaction = new Transaction("123456", "T-1000", 199.90m);

        var repository = new FakeTransactionRepository();
        repository.AddExisting(existingTransaction);

        var externalClient = new FakeExternalPosClient();
        var service = CreateService(repository, externalClient);

        var response = await service.AuthorizeAsync(
            new AuthorizeTransactionRequest("123456", 199.90m, "T-1000"),
            CancellationToken.None);

        Assert.Equal(existingTransaction.TransactionId, response.TransactionId);
        Assert.Equal(existingTransaction.Nsu, response.Nsu);
        Assert.Equal(existingTransaction.TerminalId, response.TerminalId);
        Assert.Equal(existingTransaction.Amount, response.Amount);
        Assert.Equal(0, externalClient.AuthorizeCalls);
        Assert.Equal(0, repository.AddCalls);
    }

    [Fact]
    public async Task Authorize_WhenAuthorized_ShouldPersistTransaction()
    {
        var repository = new FakeTransactionRepository();
        var externalClient = new FakeExternalPosClient();
        var service = CreateService(repository, externalClient);

        var response = await service.AuthorizeAsync(
            new AuthorizeTransactionRequest("123456", 199.90m, "T-1000"),
            CancellationToken.None);

        var persistedTransaction = await repository.GetByTerminalAndNsuAsync(
            "T-1000",
            "123456",
            CancellationToken.None);

        Assert.NotNull(persistedTransaction);
        Assert.Equal(persistedTransaction.TransactionId, response.TransactionId);
        Assert.Equal(TransactionStatus.Authorized, persistedTransaction.Status);
        Assert.Equal(1, externalClient.AuthorizeCalls);
        Assert.Equal(1, repository.AddCalls);
    }

    [Fact]
    public async Task Confirm_WhenTransactionIdInvalid_ShouldThrow()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.ConfirmAsync(
                new ConfirmTransactionRequest("AAAA"),
                CancellationToken.None));
    }

    [Fact]
    public async Task Confirm_WhenTransactionNotFound_ShouldThrow()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.ConfirmAsync(
                new ConfirmTransactionRequest(Guid.NewGuid().ToString()),
                CancellationToken.None));
    }

    [Fact]
    public async Task Confirm_WhenStatusInvalid_ShouldThrow()
    {
        var transaction = new Transaction("123456", "T-1000", 199.90m);
        transaction.Void();

        var repository = new FakeTransactionRepository();
        repository.AddExisting(transaction);

        var externalClient = new FakeExternalPosClient();
        var service = CreateService(repository, externalClient);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ConfirmAsync(
                new ConfirmTransactionRequest(transaction.TransactionId.ToString()),
                CancellationToken.None));

        Assert.Equal(0, externalClient.ConfirmCalls);
    }

    [Fact]
    public async Task Confirm_WhenTransactionAuthorized_ShouldConfirmTransaction()
    {
        var transaction = new Transaction("123456", "T-1000", 199.90m);

        var repository = new FakeTransactionRepository();
        repository.AddExisting(transaction);

        var externalClient = new FakeExternalPosClient();
        var service = CreateService(repository, externalClient);

        await service.ConfirmAsync(
            new ConfirmTransactionRequest(transaction.TransactionId.ToString()),
            CancellationToken.None);

        Assert.Equal(TransactionStatus.Confirmed, transaction.Status);
        Assert.Equal(1, externalClient.ConfirmCalls);
        Assert.Equal(1, repository.UpdateCalls);
    }

    [Fact]
    public async Task Void_WhenTransactionNotFound_ShouldThrow()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.VoidAsync(
                new VoidTransactionRequest(Guid.NewGuid().ToString(), null, null),
                CancellationToken.None));
    }

    [Fact]
    public async Task Void_WhenTransactionExists_ShouldVoidTransaction()
    {
        var transaction = new Transaction("123456", "T-1000", 199.90m);

        var repository = new FakeTransactionRepository();
        repository.AddExisting(transaction);

        var externalClient = new FakeExternalPosClient();
        var service = CreateService(repository, externalClient);

        await service.VoidAsync(
            new VoidTransactionRequest(transaction.TransactionId.ToString(), null, null),
            CancellationToken.None);

        Assert.Equal(TransactionStatus.Voided, transaction.Status);
        Assert.Equal(1, externalClient.VoidCalls);
        Assert.Equal(1, repository.UpdateCalls);
    }

    private static TransactionService CreateService(
        FakeTransactionRepository? repository = null,
        FakeExternalPosClient? externalClient = null)
    {
        return new TransactionService(
            repository ?? new FakeTransactionRepository(),
            externalClient ?? new FakeExternalPosClient());
    }

    private sealed class FakeTransactionRepository : ITransactionRepository
    {
        private readonly List<Transaction> _transactions = [];

        public int AddCalls { get; private set; }
        public int UpdateCalls { get; private set; }

        public void AddExisting(Transaction transaction)
        {
            _transactions.Add(transaction);
        }

        public Task<Transaction?> GetByTransactionIdAsync(
            Guid transactionId,
            CancellationToken cancellationToken)
        {
            var transaction = _transactions.FirstOrDefault(item =>
                item.TransactionId == transactionId);

            return Task.FromResult(transaction);
        }

        public Task<Transaction?> GetByTerminalAndNsuAsync(
            string terminalId,
            string nsu,
            CancellationToken cancellationToken)
        {
            var transaction = _transactions.FirstOrDefault(item =>
                item.TerminalId == terminalId &&
                item.Nsu == nsu);

            return Task.FromResult(transaction);
        }

        public Task<Transaction> AddAsync(
            Transaction transaction,
            CancellationToken cancellationToken)
        {
            AddCalls++;
            _transactions.Add(transaction);

            return Task.FromResult(transaction);
        }

        public Task UpdateAsync(
            Transaction transaction,
            CancellationToken cancellationToken)
        {
            UpdateCalls++;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeExternalPosClient : IExternalPosClient
    {
        public int AuthorizeCalls { get; private set; }
        public int ConfirmCalls { get; private set; }
        public int VoidCalls { get; private set; }

        public Task<bool> AuthorizeAsync(
            AuthorizeTransactionRequest request,
            CancellationToken cancellationToken)
        {
            AuthorizeCalls++;
            return Task.FromResult(true);
        }

        public Task<bool> ConfirmAsync(
            Guid transactionId,
            CancellationToken cancellationToken)
        {
            ConfirmCalls++;
            return Task.FromResult(true);
        }

        public Task<bool> VoidAsync(
            Guid transactionId,
            CancellationToken cancellationToken)
        {
            VoidCalls++;
            return Task.FromResult(true);
        }
    }
}