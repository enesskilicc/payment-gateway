using System.Text.RegularExpressions;
using PSP.DOMAIN.Enums;
using PSP.DOMAIN.Exceptions;

namespace PSP.DOMAIN.Models;

public partial class PaymentCardDetail
{
    public Guid Id { get; private set; }
    public Guid PaymentAttemptId { get; private set; }
    public string? CardToken { get; private set; }
    public string MaskedCard { get; private set; }
    public string BinNumber { get; private set; }
    public string LastFourDigits { get; private set; }
    public CardBrand CardBrand { get; private set; }
    public string? CardType { get; private set; }
    public string? CardFamily { get; private set; }
    public Guid? IssuerBankId { get; private set; }
    public bool? IsCommercialCard { get; private set; }
    public string? CountryCode { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }


    private PaymentCardDetail() { }

    public PaymentCardDetail(Guid paymentAttemptId, string cardNumber, DateTimeOffset now)
    {
        VerifyCardNum(cardNumber);

        Id = Guid.CreateVersion7();
        PaymentAttemptId = paymentAttemptId;
        BinNumber = cardNumber[..6];
        LastFourDigits = cardNumber[^4..];
        MaskedCard = MaskCardNum(cardNumber);
        CardBrand = DecideCardBrand(cardNumber);
        CreatedAt = now;
    }

    [GeneratedRegex(@"\A[0-9]{12,19}\z")]
    private static partial Regex CardNumRegex();

    private static CardBrand DecideCardBrand(string cardNum)
    {
        var firstTwo = int.Parse(cardNum[..2]);
        var firstFour = int.Parse(cardNum[..4]);

        if (cardNum[0] == '4')
            return CardBrand.Visa;

        if (firstTwo is >= 51 and <= 55 || firstFour is >= 2221 and <= 2720)
            return CardBrand.Mastercard;

        if (firstFour == 9792)
            return CardBrand.Troy;

        if (firstTwo is 34 or 37)
            return CardBrand.Amex;

        return CardBrand.Other;
    }

    private static void VerifyCardNum(string cardNum)
    {
        if (string.IsNullOrWhiteSpace(cardNum) || !CardNumRegex().IsMatch(cardNum) || !LuhnCheck(cardNum))
            throw new DomainValidationException(DomainErrorCodes.InvalidCardNum, "Kart numarası geçersiz!");
    }

    private static bool LuhnCheck(string cardNum)
    {
        var sum = 0;
        var doubleDigit = false;

        for (var i = cardNum.Length - 1; i >= 0; i--)
        {
            var digit = cardNum[i] - '0';

            if (doubleDigit)
            {
                digit *= 2;

                if (digit > 9)
                    digit -= 9;
            }

            sum += digit;
            doubleDigit = !doubleDigit;
        }

        return sum % 10 == 0;
    }

    private static string MaskCardNum(string cardNum)
    {
        return cardNum[..6] + new string('*', cardNum.Length - 10) + cardNum[^4..];
    }
}
