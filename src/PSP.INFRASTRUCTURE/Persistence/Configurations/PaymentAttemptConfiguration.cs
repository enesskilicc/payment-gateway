using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PSP.DOMAIN.Models;

namespace PSP.INFRASTRUCTURE.Persistence.Configurations;

public class PaymentAttemptConfiguration : IEntityTypeConfiguration<PaymentAttempt>
{
    public void Configure(EntityTypeBuilder<PaymentAttempt> builder)
    {
        builder.ToTable("PaymentAttempt", "payments");
        builder.HasKey(x => x.Id);
        
        builder.OwnsMoney(x => x.RequestedAmount, "RequestedAmount", "RequestedCurrency");

        builder.Property(x => x.PaymentMethod).IsStatus();

        builder.Property(x => x.Status).IsStatus();

        builder.Property(x => x.FailureCode).IsCode(50);
        builder.Property(x => x.FailureMessage).HasMaxLength(500);

        builder.HasOne<Payment>()
            .WithMany(x=>x.PaymentAttempts)
            .HasForeignKey(x => x.PaymentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_PaymentAttempt_Payment");

        builder.HasIndex(x => new { x.PaymentId, x.AttemptNumber }).IsUnique()
            .HasDatabaseName("UX_PaymentAttempt_PaymentId_AttemptNumber");
    }
}