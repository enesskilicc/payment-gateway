namespace PSP.CONTRACTS.Payments;

public sealed record PaymentResponse(
    Guid Id,
    long Amount,
    long CapturedAmount,
    long RefundedAmount,
    string Currency,
    string Status,
    string MerchantOrderId,
    DateTimeOffset CreatedAt);
