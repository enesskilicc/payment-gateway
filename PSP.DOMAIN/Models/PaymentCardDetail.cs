namespace PSP.DOMAIN.Models;

public class PaymentCardDetail
{
    public Guid Id { get; private set; }
    public Guid PaymentAttemptId { get; private set; }
    public string CardToken { get; private set; }
    public string MaskedCard { get; private set; }
    public string BinNumber { get; private set; }
    public string LastFourDigits { get; private set; }
    public string CardBrand { get; private set; }
    public string CardType { get; private set; }
    public string CardFamily { get; private set; }
    public Guid IssuerBankId { get; private set; }
    public bool IsCommercialCard { get; private set; }
    public string CountryCode { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }


    public PaymentCardDetail(Guid paymentAttemptId, string cardToken, string maskedCard, string binNumber,
        string lastFourDigits, string cardBrand, string cardType, string cardFamily, Guid issuerBankId,
        bool isCommercialCard, string countryCode)
    {
        Id = Guid.NewGuid();
        PaymentAttemptId = paymentAttemptId;
        CardToken = cardToken;
        MaskedCard = maskedCard;
        BinNumber = binNumber;
        LastFourDigits = lastFourDigits;
        CardBrand = cardBrand;
        CardType = cardType;
        CardFamily = cardFamily;
        IsCommercialCard = isCommercialCard;
        CountryCode = countryCode;
        IssuerBankId = issuerBankId;
        CreatedAt = DateTimeOffset.UtcNow;
    }
}