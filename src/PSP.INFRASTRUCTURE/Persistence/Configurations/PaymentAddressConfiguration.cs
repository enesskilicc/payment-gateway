using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PSP.DOMAIN.Models;

namespace PSP.INFRASTRUCTURE.Persistence.Configurations;

public class PaymentAddressConfiguration : IEntityTypeConfiguration<PaymentAddress>
{
    public void Configure(EntityTypeBuilder<PaymentAddress> builder)
    {
        builder.ToTable("PaymentAddress", "payments");
        builder.HasKey(p => p.Id);

        builder.Property(x => x.AddressType).IsStatus();

        builder.Property(x => x.ContactName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.PhoneNumber).HasMaxLength(20);
        builder.Property(x => x.AddressLine1).HasMaxLength(255).IsRequired();
        builder.Property(x => x.AddressLine2).HasMaxLength(255);
        builder.Property(x => x.District).HasMaxLength(100);
        builder.Property(x => x.City).HasMaxLength(100).IsRequired();
        builder.Property(x => x.State).HasMaxLength(100);
        builder.Property(x => x.CountryCode).IsCode(2).IsRequired();
        builder.Property(x => x.PostalCode).HasMaxLength(10);

        builder.HasOne<Payment>()
            .WithMany(x=>x.Addresses)
            .HasForeignKey(x => x.PaymentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_PaymentAddress_Payment");

        builder.HasIndex(x => new { x.PaymentId, x.AddressType }).IsUnique()
            .HasDatabaseName("UX_PaymentAddress_PaymentId_AddressType");
    }
}