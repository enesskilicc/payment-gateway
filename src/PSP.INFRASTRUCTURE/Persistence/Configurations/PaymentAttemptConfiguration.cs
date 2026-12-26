using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PSP.DOMAIN.Models;

namespace PSP.INFRASTRUCTURE.Persistence.Configurations;

public class PaymentAttemptConfiguration : IEntityTypeConfiguration<PaymentAttempt>
{
    public void Configure(EntityTypeBuilder<PaymentAttempt> builder)
    {
        builder.ToTable("payment_attempts");
        builder.HasKey(x => x.Id);
        
        builder.OwnsOne(x => x.RequestedAmount, money =>
        {
            money.Property(x => x.Amount)
                .HasColumnName("requested_amount");

            money.Property(x => x.Currency)
                .HasColumnName("requested_currency")
                .HasMaxLength(3)
                .IsRequired();
        });

        builder.Property(x => x.PaymentMethod)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.FailureCode).HasMaxLength(50);
        builder.Property(x => x.FailureMessage).HasMaxLength(500);

        builder.HasOne<Payment>()
            .WithMany(x=>x.PaymentAttempts)
            .HasForeignKey(x => x.PaymentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.PaymentId, x.AttemptNumber }).IsUnique();
    }
}