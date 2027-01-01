namespace PSP.CONTRACTS.Payments;

public sealed record CompleteSaleRequest(
    Guid TransactionId,
    bool Approved,
    string? BankTransactionId,
    string? AuthCode,
    string? Rrn,
    string? ResponseCode,
    string? ResponseMessage);