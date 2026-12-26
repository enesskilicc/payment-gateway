using PSP.DOMAIN.Enums;
using PSP.DOMAIN.Exceptions;

namespace PSP.DOMAIN.Models;

public class PaymentItem
{
    public Guid Id { get; private set; }
    public Guid PaymentId { get; private set; }
    public string MerchantItemId { get; private set; }
    public string Name { get; private set; }
    public string? Description { get; private set; }
    public string? Category { get; private set; }
    public ItemType ItemType { get; private set; }
    public int Quantity { get; private set; }
    public Money UnitAmount { get; private set; }
    public Money TaxAmount { get; private set; }
    public Money DiscountAmount { get; private set; }
    public Money TotalAmount { get; private set; }

    private PaymentItem() { }

    public PaymentItem(Guid paymentId, string merchantItemId, string name, string? description, string? category,
        ItemType itemType, int quantity, Money unitAmount, Money taxAmount, Money discountAmount)
    {
        if (quantity <= 0)
            throw new DomainValidationException(DomainErrorCodes.InvalidItemQuantity, "Ürün adedi en az 1 olmalı!");

        EnsureNotNegative(unitAmount, "Birim fiyat negatif olamaz!");
        EnsureNotNegative(taxAmount, "Vergi tutarı negatif olamaz!");
        EnsureNotNegative(discountAmount, "İndirim tutarı negatif olamaz!");

        var grossAmount = unitAmount.Multiply(quantity);

        if (discountAmount.IsGreaterThan(grossAmount))
            throw new DomainValidationException(DomainErrorCodes.InvalidItemAmount,
                "İndirim, ürün tutarından büyük olamaz!");

        Id = Guid.CreateVersion7();
        PaymentId = paymentId;
        MerchantItemId = Guard.Required(merchantItemId, 50, DomainErrorCodes.InvalidPaymentItem, "Ürün numarası geçersiz!");
        Name = Guard.Required(name, 200, DomainErrorCodes.InvalidPaymentItem, "Ürün adı geçersiz!");
        Description = Guard.Optional(description, 500, DomainErrorCodes.InvalidPaymentItem, "Ürün açıklaması geçersiz!");
        Category = Guard.Optional(category, 100, DomainErrorCodes.InvalidPaymentItem, "Ürün kategorisi geçersiz!");
        ItemType = itemType;
        Quantity = quantity;
        UnitAmount = unitAmount with { };
        TaxAmount = taxAmount with { };
        DiscountAmount = discountAmount with { };
        TotalAmount = grossAmount.Subtract(discountAmount).Add(taxAmount);
    }

    private static void EnsureNotNegative(Money amount, string errorMessage)
    {
        ArgumentNullException.ThrowIfNull(amount);

        if (amount.Amount < 0)
            throw new DomainValidationException(DomainErrorCodes.InvalidItemAmount, errorMessage);
    }
}
