namespace PosTransactions.Application.DTOs;

public sealed record VoidTransactionRequest(
    string? TransactionId,
    string? Nsu,
    string? TerminalId);
