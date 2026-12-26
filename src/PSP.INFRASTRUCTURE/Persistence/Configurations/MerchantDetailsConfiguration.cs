using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PSP.DOMAIN.Models;

namespace PSP.INFRASTRUCTURE.Persistence.Configurations;

public class MerchantDetailsConfiguration : IEntityTypeConfiguration<MerchantDetails>
{
    public void Configure(EntityTypeBuilder<MerchantDetails> builder)
    {
        builder.ToTable("MerchantDetails", "merchants");
        builder.HasKey(merchantDetails => merchantDetails.MerchantId);

        builder.Property(x => x.LegalName)
            .IsRequired().HasMaxLength(200).UseCollation(Collations.Turkish);

        builder.Property(x => x.Email)
            .IsRequired().HasMaxLength(254);

        builder.Property(x => x.Phone)
            .IsRequired().IsCode(16);

        builder.Property(x => x.Mcc)
            .IsRequired().IsCode(4);

        builder.Property(x => x.AddressLine)
            .IsRequired().HasMaxLength(500);

        builder.Property(x => x.District)
            .IsRequired().HasMaxLength(100);

        builder.Property(x => x.City)
            .IsRequired().HasMaxLength(100);

        builder.Property(x => x.PostalCode)
            .IsRequired().HasMaxLength(10);

        builder.Property(x => x.CountryCode)
            .IsRequired().IsCode(2);
    }
}