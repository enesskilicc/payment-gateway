using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PSP.DOMAIN.Models;

namespace PSP.INFRASTRUCTURE.Persistence.Configurations;

public class PaymentItemConfiguration : IEntityTypeConfiguration<PaymentItem>
{
    public void Configure(EntityTypeBuilder<PaymentItem> builder)
    {
        builder.ToTable("PaymentItem", "payments");
        builder.HasKey(p => p.Id);
        
        builder.OwnsMoney(x => x.UnitAmount, "UnitAmount", "UnitCurrency");
        
        builder.OwnsMoney(x => x.TaxAmount, "TaxAmount", "TaxCurrency");
        
        builder.OwnsMoney(x => x.DiscountAmount, "DiscountAmount", "DiscountCurrency");
        
        builder.OwnsMoney(x => x.TotalAmount, "TotalAmount", "TotalCurrency");
        
        builder.Property(x => x.ItemType).IsStatus();

        builder.Property(x => x.MerchantItemId).HasMaxLength(50).UseCollation(Collations.CaseSensitive).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.Category).HasMaxLength(100);

        builder.HasOne<Payment>()
            .WithMany(x=>x.Items)
            .HasForeignKey(x => x.PaymentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_PaymentItem_Payment");
    }
}