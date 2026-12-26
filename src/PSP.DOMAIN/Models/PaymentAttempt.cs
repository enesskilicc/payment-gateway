using PSP.DOMAIN.Enums;
using PSP.DOMAIN.Exceptions;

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

    public PaymentAttempt(Guid paymentId, int attemptNumber, PaymentMethod paymentMethod, Money requestedAmount,
        DateTimeOffset now)
    {
        Id = Guid.CreateVersion7();
        PaymentId = paymentId;
        AttemptNumber = attemptNumber;
        PaymentMethod = paymentMethod;
        RequestedAmount = requestedAmount;
        Status = PaymentAttemptStatus.Pending;
        CreatedAt = now;
    }


    public void Succeed(DateTimeOffset now)
    {
        if (Status != PaymentAttemptStatus.Pending)
            throw new DomainConflictException(DomainErrorCodes.PaymentAttemptAlreadyCompleted,
                "Ödeme denemesi zaten sonuçlanmış!");
        
        Status = PaymentAttemptStatus.Succeeded;
        CompletedAt = now;
    }

    public void Fail(string code, string message, DateTimeOffset now)
    {
        if (Status != PaymentAttemptStatus.Pending)
            throw new DomainConflictException(DomainErrorCodes.PaymentAttemptAlreadyCompleted,
                "Ödeme denemesi zaten sonuçlanmış!");
        
        Status = PaymentAttemptStatus.Failed;
        CompletedAt = now;
        FailureCode = code;
        FailureMessage = message;
    }

    public void SetPaymentCardDetail(PaymentCardDetail cardDetail)
    {
        ArgumentNullException.ThrowIfNull(cardDetail);
        
        if(CardDetail is not null)
            throw new DomainConflictException(DomainErrorCodes.PaymentAttemptCardAlreadySet,
                "Bu deneme için kart bilgisi zaten var!");
        
        CardDetail = cardDetail;
    }
}