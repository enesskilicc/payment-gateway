using PSP.DOMAIN.Enums;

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

    public Transaction(Guid paymentAttemptId, TransactionType transactionType, Money amount, Guid? parentTransactionId = null)
    {
        Id = Guid.NewGuid();
        PaymentAttemptId = paymentAttemptId;
        ParentTransactionId = parentTransactionId;
        TransactionType = transactionType;
        Amount = amount;
        Status = TransactionStatus.Pending;
        CreatedAt = DateTimeOffset.UtcNow;
    }


    public void Succeed(ProviderResponse providerResponse)
    {
        if (Status != TransactionStatus.Pending)
            throw new InvalidOperationException("Transaction durumu uyuşmuyor!");
        
        Apply(providerResponse);
        
        Status = TransactionStatus.Succeeded;
        CompletedAt = DateTimeOffset.UtcNow;
        
    }

    public void Fail(ProviderResponse providerResponse)
    {
        if (Status != TransactionStatus.Pending)
            throw new InvalidOperationException("Transaction durumu uyuşmuyor!");
        
        Apply(providerResponse);
        Status = TransactionStatus.Failed;
        CompletedAt = DateTimeOffset.UtcNow;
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