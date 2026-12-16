using PSP.DOMAIN.Enums;

namespace PSP.DOMAIN.Models;

public class PaymentAttempt
{
    public Guid Id { get; private set; }
    public Guid PaymentId { get; private set; }
    public int AttemptNumber { get; private set; }
    public PaymentMethod PaymentMethod { get; private set; }
    public Guid? ProviderId { get; private set; }
    public Guid? VirtualPosId { get; private set; }
    public PaymentAttemptStatus Status { get; private set; }
    public Money RequestedAmount { get; private set; }
    public string? FailureCode { get; private set; }
    public string? FailureMessage { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public PaymentCardDetail? CardDetail { get; private set; }

    private PaymentAttempt() { }

    public PaymentAttempt(Guid paymentId, int attemptNumber, PaymentMethod paymentMethod, Money requestedAmount)
    {
        Id = Guid.NewGuid();
        PaymentId = paymentId;
        AttemptNumber = attemptNumber;
        PaymentMethod = paymentMethod;
        RequestedAmount = requestedAmount;
        Status = PaymentAttemptStatus.Pending;
        CreatedAt = DateTimeOffset.UtcNow;
    }


    public void Succeed()
    {
        if (Status != PaymentAttemptStatus.Pending)
            throw new InvalidOperationException("Payment attempt status is invalid.");
        
        Status = PaymentAttemptStatus.Succeeded;
        CompletedAt =  DateTimeOffset.UtcNow;
    }

    public void Fail(string code,string message)
    {
        if (Status != PaymentAttemptStatus.Pending)
            throw new InvalidOperationException("Payment attempt status is invalid.");
        
        Status = PaymentAttemptStatus.Failed;
        CompletedAt =  DateTimeOffset.UtcNow;
        FailureCode = code;
        FailureMessage = message;
    }

    public void SetPaymentCardDetail(PaymentCardDetail cardDetail)
    {
        ArgumentNullException.ThrowIfNull(cardDetail);
        
        if(CardDetail is not null)
            throw new InvalidOperationException("Bu işlem için kart bilgisi zaten var!.");
        
        CardDetail = cardDetail;
    }
}