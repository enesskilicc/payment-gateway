using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PSP.DOMAIN.Enums;

namespace PSP.APPLICATION.Payments
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record CreatePaymentRequest : IValidatableObject
    {
        public string MerchantOrderId { get; init; } = null!;

        [Range(typeof(long), "1", "1000000000")]
        public long Amount { get; init; }

        public string Currency { get; init; } = null!;
        public string? Description { get; init; }
        [AllowedValues(1, 2, 3, 6, 9, 12)] 
        public int InstallmentCount { get; init; } = 1;

        public CaptureMethod CaptureMethod { get; init; } = CaptureMethod.Automatic;
        public PaymentChannel PaymentChannel { get; init; } = PaymentChannel.Web;
        public PaymentMethodRequest PaymentMethod { get; init; } = null!;
        public PaymentCustomerRequest Customer { get; init; } = null!;
        public PaymentAddressRequest BillingAddress { get; init; } = null!;
        public PaymentAddressRequest? ShippingAddress { get; init; }
        [MinLength(1)] 
        public List<BasketItemRequest> BasketItems { get; init; } = [];
        
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (BasketItems.Any(x => x is null))
            {
                yield return new ValidationResult("Sepet boş gönderilemez!", [nameof(BasketItems)]);
                yield break;
            }
            if(ShippingAddress is null && BasketItems.Any(x=>x.ItemType == ItemType.Physical))
                yield return new ValidationResult("Fiziksel ürünlerde teslimat adresi girilmelidir!", [nameof(ShippingAddress)]);
            
            
            if(BasketItems.Sum(x=>x.UnitPrice * x.Quantity) != Amount)
                yield return new ValidationResult("Sepet tutarı toplam tutar ile uyuşmuyor!", [nameof(Amount)]);
        }
    }
}
