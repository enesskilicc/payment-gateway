using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PSP.DOMAIN.Models;

namespace PSP.INFRASTRUCTURE.Persistence.Configurations;

public class PaymentCustomerConfiguration : IEntityTypeConfiguration<PaymentCustomer>
{
    public void Configure(EntityTypeBuilder<PaymentCustomer> builder)
    {
        builder.ToTable("PaymentCustomer", "payments");
        builder.HasKey(p => p.Id);

        builder.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(254).IsRequired();
        builder.Property(x => x.PhoneNumber).HasMaxLength(20);
        builder.Property(x => x.IpAddress).IsCode(45);

        builder.HasOne<Payment>()
            .WithOne(x=>x.Customer)
            .HasForeignKey<PaymentCustomer>(x => x.PaymentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_PaymentCustomer_Payment");

        builder.HasIndex(x => x.PaymentId).IsUnique()
            .HasDatabaseName("UX_PaymentCustomer_PaymentId");
    }
}