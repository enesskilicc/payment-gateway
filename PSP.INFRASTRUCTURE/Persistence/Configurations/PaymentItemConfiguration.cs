using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PSP.DOMAIN.Models;

namespace PSP.INFRASTRUCTURE.Persistence.Configurations;

public class PaymentItemConfiguration : IEntityTypeConfiguration<PaymentItem>
{
    public void Configure(EntityTypeBuilder<PaymentItem> builder)
    {
        builder.ToTable("payment_items");
        builder.HasKey(p => p.Id);
        
        builder.OwnsOne(x => x.UnitAmount, money =>
        {
            money.Property(x => x.Amount)
                .HasColumnName("unit_amount");

            money.Property(x => x.Currency)
                .HasColumnName("unit_currency")
                .HasMaxLength(3)
                .IsRequired();
        });
        
        builder.OwnsOne(x => x.TaxAmount, money =>
        {
            money.Property(x => x.Amount)
                .HasColumnName("tax_amount");

            money.Property(x => x.Currency)
                .HasColumnName("tax_currency")
                .HasMaxLength(3)
                .IsRequired();
        });
        
        builder.OwnsOne(x => x.DiscountAmount, money =>
        {
            money.Property(x => x.Amount)
                .HasColumnName("discount_amount");

            money.Property(x => x.Currency)
                .HasColumnName("discount_currency")
                .HasMaxLength(3)
                .IsRequired();
        });
        
        builder.OwnsOne(x => x.TotalAmount, money =>
        {
            money.Property(x => x.Amount)
                .HasColumnName("total_amount");

            money.Property(x => x.Currency)
                .HasColumnName("total_currency")
                .HasMaxLength(3)
                .IsRequired();
        });
        
        builder.Property(x => x.ItemType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.MerchantItemId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.Category).HasMaxLength(100);

        builder.HasOne<Payment>()
            .WithMany(x=>x.Items)
            .HasForeignKey(x => x.PaymentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}