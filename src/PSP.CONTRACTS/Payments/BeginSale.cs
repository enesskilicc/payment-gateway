namespace PSP.CONTRACTS.Payments;

public sealed record BeginSaleRequest(Guid PaymentId);

public sealed record BeginSaleResponse(Guid TransactionId, long Amount, string Currency);