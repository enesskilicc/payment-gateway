using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PSP.APPLICATION.Payments;

public sealed record PaymentCardRequest
{
    [StringLength(100, MinimumLength = 2)]
    public string CardHolderName { get; init; } = null!;
    [RegularExpression("^[0-9]{12,19}$")]
    public string CardNumber { get; init; } = null!;
    [Range(2000, 2100)]
    public int ExpiryYear { get; init; } 
    [Range(1, 12)]
    public int ExpiryMonth { get; init; }
    [RegularExpression("^[0-9]{3,4}$")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWriting)]
    public string Cvv { get; init; } = null!;
    
    public override string ToString() => "[kart bilgisi gizli]";

}