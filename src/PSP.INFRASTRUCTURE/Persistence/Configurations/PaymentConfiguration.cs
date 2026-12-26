using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PSP.DOMAIN.Models;

namespace PSP.INFRASTRUCTURE.Persistence.Configurations
{
    public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.ToTable("Payment", "payments");
            builder.HasKey(x => x.Id);
            builder.HasIndex(x => new { x.MerchantId, x.MerchantOrderId });
            builder.HasIndex(x => new { x.MerchantId, x.CreatedAt });

            builder.OwnsMoney(x => x.Amount, "Amount", "Currency");

            builder.OwnsMoney(x => x.CapturedAmount, "CapturedAmount", "CapturedCurrency");

            builder.OwnsMoney(x => x.RefundedAmount, "RefundedAmount", "RefundedCurrency");
            
            builder.OwnsMoney(x => x.AuthorizedAmount, "AuthorizedAmount", "AuthorizedCurrency");

            builder.Property(x => x.Status).IsStatus();


            builder.HasOne<Merchant>()
                .WithMany()
                .HasForeignKey(x => x.MerchantId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_Payment_Merchant");

            builder.Property(x => x.MerchantOrderId).IsCode(50)
                .IsRequired();

            builder.Property(x => x.RowVersion).IsRowVersion();

            builder.Ignore(x => x.RemainingRefundable);

            builder.Property(x => x.Description).HasMaxLength(255);
            
            builder.Property(x => x.PaymentChannel).IsStatus();
            
            builder.Property(x => x.CaptureMethod).IsStatus();
        }
    }
}
