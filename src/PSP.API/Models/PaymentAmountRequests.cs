namespace PSP.API.Models;

public sealed record CapturePaymentBody(long? Amount);

public sealed record RefundPaymentBody(long? Amount);
