using System.ComponentModel.DataAnnotations;
using PSP.DOMAIN.Enums;

namespace PSP.APPLICATION.Payments;

public sealed record PaymentMethodRequest : IValidatableObject
{
    [Required]
    public PaymentMethod? Type { get; init; }

    public PaymentCardRequest? Card { get; init; }
    
    
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Type == PaymentMethod.Card && Card is null)
        {
            yield return new ValidationResult("Ödeme tipi kart olan işlemlerde kart bilgisi gönderilmelidir!", [nameof(Card)]);
            yield break;
        }

        if (Type == PaymentMethod.Wallet)
        {
            yield return new ValidationResult("Cüzdan ödeme tipi henüz desteklenmiyor!", [nameof(Type)]);
        }
    }
}