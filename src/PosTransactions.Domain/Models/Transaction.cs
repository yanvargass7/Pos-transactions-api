using PosTransactions.Domain.Enums;

namespace PosTransactions.Domain.Models;

public sealed class Transaction
{
    public Guid TransactionId { get; private set; }
    public string Nsu { get; private set; } = string.Empty;
    public string TerminalId { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public TransactionStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Transaction()
    {
    }

    public Transaction(string nsu, string terminalId, decimal amount)
    {
        TransactionId = Guid.NewGuid();
        Nsu = nsu;
        TerminalId = terminalId;
        Amount = amount;
        Status = TransactionStatus.Authorized;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void Confirm()
    {
        if (Status == TransactionStatus.Confirmed)
        {
            return;
        }

        if (Status != TransactionStatus.Authorized)
        {
            throw new InvalidOperationException("Only authorized transactions can be confirmed.");
        }

        Status = TransactionStatus.Confirmed;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Void()
    {
        if (Status == TransactionStatus.Voided)
        {
            return;
        }

        Status = TransactionStatus.Voided;
        UpdatedAt = DateTime.UtcNow;
    }
}
