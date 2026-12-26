using PSP.DOMAIN.Enums;
using PSP.DOMAIN.Exceptions;

namespace PSP.DOMAIN.Models;

public class Transaction
{
    public Guid Id { get; private set; }
    public Guid PaymentAttemptId { get; private set; }
    public Guid? ParentTransactionId { get; private set; }
    public TransactionType TransactionType { get; private set; }
    public Money Amount { get; private set; }
    public TransactionStatus Status { get; private set; }
    public string? ProviderReference { get; private set; }
    public string? ProviderTransactionId { get; private set; }
    public string? AuthCode { get; private set; }
    public string? Rrn { get; private set; }
    public string? Stan { get; private set; }
    public string? ResponseCode { get; private set; }
    public string? ResponseMessage { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    private Transaction()
    {
    }

    public Transaction(Guid paymentAttemptId, TransactionType transactionType, Money amount, DateTimeOffset now,
        Guid? parentTransactionId = null)
    {
        Id = Guid.CreateVersion7();
        PaymentAttemptId = paymentAttemptId;
        ParentTransactionId = parentTransactionId;
        TransactionType = transactionType;
        Amount = amount;
        Status = TransactionStatus.Pending;
        CreatedAt = now;
    }


    public void Succeed(ProviderResponse providerResponse, DateTimeOffset now)
    {
        if (Status != TransactionStatus.Pending)
            throw new DomainConflictException(DomainErrorCodes.TransactionAlreadyCompleted,
                "Banka işlemi zaten sonuçlanmış!");
        
        Apply(providerResponse);
        
        Status = TransactionStatus.Succeeded;
        CompletedAt = now;
        
    }

    public void Fail(ProviderResponse providerResponse, DateTimeOffset now)
    {
        if (Status != TransactionStatus.Pending)
            throw new DomainConflictException(DomainErrorCodes.TransactionAlreadyCompleted,
                "Banka işlemi zaten sonuçlanmış!");
        
        Apply(providerResponse);
        Status = TransactionStatus.Failed;
        CompletedAt = now;
    }

    private void Apply(ProviderResponse providerResponse)
    {
        ProviderReference  = providerResponse.ProviderReference;
        ProviderTransactionId = providerResponse.ProviderTransactionId;
        AuthCode = providerResponse.AuthCode;
        Rrn = providerResponse.Rrn;
        Stan = providerResponse.Stan;
        ResponseCode = providerResponse.ResponseCode;
        ResponseMessage = providerResponse.ResponseMessage;
    }
}