namespace PSP.WEB.Dtos.Payment;

public sealed record PaymentDto ( long Amount,
    long CapturedAmount,
    long RefundedAmount,
    string Currency,
    string Status,
    string MerchantOrderId,
    DateTimeOffset CreatedAt);