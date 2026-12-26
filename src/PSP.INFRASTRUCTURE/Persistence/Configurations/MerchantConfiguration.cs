using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PSP.DOMAIN.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace PSP.INFRASTRUCTURE.Persistence.Configurations
{
    public class MerchantConfiguration : IEntityTypeConfiguration<Merchant>
    {
        public void Configure(EntityTypeBuilder<Merchant> builder)
        {
            builder.ToTable("Merchant","merchants");
            builder.HasKey(x => x.Id);

            builder.HasOne(x => x.Details).WithOne().HasForeignKey<MerchantDetails>(x => x.MerchantId)
                .HasConstraintName("FK_MerchantDetails_Merchant");
            builder.Property(x => x.Name)
                .HasMaxLength(100)
                .UseCollation("Turkish_100_CI_AS_SC")
                .IsRequired();

            builder.Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsUnicode(false)
                .IsRequired();
        }
    }
}