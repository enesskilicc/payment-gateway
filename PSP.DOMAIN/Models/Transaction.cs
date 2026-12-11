namespace PSP.DOMAIN.Models;

public class Transaction
{
    public Guid Id { get; private set; }
    public Guid PaymentAttemptId { get; private set; }
    public Guid PaymenTransactionId { get; private set; }
    public string TransactionType { get; private set; }
    public Money Amount { get; private set; }
    public string Status { get; private set; }
    public string ProviderReference { get; private set; }
    public string ProviderTransactionId { get; private set; }
    public string AuthCode { get; private set; }
    public string Rrn { get; private set; }
    public string Stan { get; private set; }
    public string ResponseCode { get; private set; }
    public string ResponseMessage { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset CompletedAt { get; private set; }
    
    private Transaction() { }

    public Transaction(Guid paymentAttemptId, Guid paymenTransactionId, string transactionType, Money amount,
        string status, string providerReference, string providerTransactionId, string authCode, string rrn, string stan,
        string responseCode, string responseMessage)
    {
        Id = Guid.NewGuid();
        PaymentAttemptId = paymentAttemptId;
        PaymenTransactionId = paymenTransactionId;
        TransactionType = transactionType;
        Amount = amount;
        Status = status;
        ProviderReference = providerReference;
        ProviderTransactionId = providerTransactionId;
        AuthCode = authCode;
        Rrn = rrn;
        Stan = stan;
        ResponseCode = responseCode;
        ResponseMessage = responseMessage;
        CreatedAt = DateTimeOffset.UtcNow;
    }
}