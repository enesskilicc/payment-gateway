using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PSP.DOMAIN.Models;

namespace PSP.INFRASTRUCTURE.Persistence.Configurations
{
    public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.ToTable("payments");
            builder.HasKey(x => x.Id);
            builder.HasIndex(x => new { x.MerchantId, x.MerchantOrderId });
            builder.HasIndex(x => new { x.MerchantId, x.CreatedAt });

            builder.OwnsOne(x => x.Amount, money =>
            {
                money.Property(x => x.Amount)
                    .HasColumnName("amount");

                money.Property(x => x.Currency)
                    .HasColumnName("currency")
                    .HasMaxLength(3)
                    .IsRequired();
            });

            builder.OwnsOne(x => x.CapturedAmount, money =>
            {
                money.Property(x => x.Amount)
                    .HasColumnName("captured_amount");

                money.Property(x => x.Currency)
                    .HasColumnName("captured_currency")
                    .HasMaxLength(3)
                    .IsRequired();
            });

            builder.OwnsOne(x => x.RefundedAmount, money =>
            {
                money.Property(x => x.Amount)
                    .HasColumnName("refunded_amount");

                money.Property(x => x.Currency)
                    .HasColumnName("refunded_currency")
                    .HasMaxLength(3)
                    .IsRequired();
            });
            
            builder.OwnsOne(x => x.AuthorizedAmount, money =>
            {
                money.Property(x => x.Amount)
                    .HasColumnName("authorized_amount");

                money.Property(x => x.Currency)
                    .HasColumnName("authorized_currency")
                    .HasMaxLength(3)
                    .IsRequired();
            });

            builder.Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();


            builder.HasOne<Merchant>()
                .WithMany()
                .HasForeignKey(x => x.MerchantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Property(x => x.MerchantOrderId)
                .HasMaxLength(50)
                .IsRequired();

            builder.Ignore(x => x.RemainingRefundable);

            builder.Property(x => x.Description).HasMaxLength(255);
            
            builder.Property(x => x.PaymentChannel)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();
            
            builder.Property(x => x.CaptureMethod)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();
        }
    }
}
