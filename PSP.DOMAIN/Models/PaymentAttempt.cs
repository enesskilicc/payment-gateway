using PSP.DOMAIN.Enums;

namespace PSP.DOMAIN.Models;

public class PaymentAttempt
{
    public Guid Id { get; private set; }
    public Guid PaymentId { get; private set; }
    public int AttemptNumber { get; private set; }
    public PaymentMethod PaymentMethod { get; private set; }
    public Guid ProviderId { get; private set; }
    public Guid VirtualPosId { get; private set; }
    public string Status { get; private set; }
    public Money RequestedAmount { get; private set; }
    public string FailureCode { get; private set; }
    public string FailureMessage { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset CompletedAt { get; private set; }

    private PaymentAttempt() { }

    public PaymentAttempt(Guid paymentId, int attemptNumber, PaymentMethod paymentMethod, Guid providerId,
        Guid virtualPosId, string status, Money requestedAmount, string failureCode,
        string failureMessage)
    {
        Id = Guid.NewGuid();
        PaymentId = paymentId;
        AttemptNumber = attemptNumber;
        PaymentMethod = paymentMethod;
        RequestedAmount = requestedAmount;
        ProviderId = providerId;
        VirtualPosId = virtualPosId;
        Status = status;
        RequestedAmount = requestedAmount;
        FailureCode = failureCode;
        FailureMessage = failureMessage;
        CreatedAt = DateTimeOffset.UtcNow;
    }
}