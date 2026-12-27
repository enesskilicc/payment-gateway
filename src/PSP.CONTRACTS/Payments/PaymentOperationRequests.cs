namespace PSP.CONTRACTS.Payments;

public sealed record GetPaymentRequest(Guid PaymentId);

public sealed record ConfirmPaymentRequest(Guid PaymentId);

public sealed record CapturePaymentRequest(Guid PaymentId, long? Amount);

public sealed record VoidPaymentRequest(Guid PaymentId);

public sealed record RefundPaymentRequest(Guid PaymentId, long? Amount);
