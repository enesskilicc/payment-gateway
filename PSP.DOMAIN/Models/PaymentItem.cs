using PSP.DOMAIN.Enums;

namespace PSP.DOMAIN.Models;

public class PaymentItem
{
    public Guid Id { get; private set; }
    public Guid PaymentId { get; private set; }
    public string MerchantItemId { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public string Category { get; private set; }
    public ItemType ItemType { get; private set; }
    public int Quantity { get; private set; }
    public Money UnitAmount { get; private set; }
    public Money TaxAmount { get; private set; }
    public Money DiscountAmount { get; private set; }
    public Money TotalAmount { get; private set; }

    private PaymentItem() { }

    public PaymentItem(Guid paymentId, string merchantItemId, string name, string description, string category,
        ItemType itemType, int quantity, Money unitAmount, Money taxAmount, Money discountAmount, Money totalAmount)
    {
        Id = Guid.NewGuid();
        PaymentId = paymentId;
        MerchantItemId = merchantItemId;
        Name = name;
        Description = description;
        Category = category;
        ItemType = itemType;
        Quantity = quantity;
        UnitAmount = unitAmount;
        TaxAmount = taxAmount;
        DiscountAmount = discountAmount;
        TotalAmount = totalAmount;
    }
}