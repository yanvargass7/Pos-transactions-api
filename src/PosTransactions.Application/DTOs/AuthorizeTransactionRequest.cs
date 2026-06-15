namespace PosTransactions.Application.DTOs;

public sealed record AuthorizeTransactionRequest(
    string Nsu,
    decimal Amount,
    string TerminalId);
