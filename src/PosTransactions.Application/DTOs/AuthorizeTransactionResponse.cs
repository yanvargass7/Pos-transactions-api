namespace PosTransactions.Application.DTOs;

public sealed record AuthorizeTransactionResponse(
    string Nsu,
    decimal Amount,
    string TerminalId,
    Guid TransactionId);
