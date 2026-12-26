using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PSP.DOMAIN.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace PSP.INFRASTRUCTURE.Persistence.Configurations
{
    public class ApiKeyConfiguration : IEntityTypeConfiguration<ApiKey>
    {
        public void Configure(EntityTypeBuilder<ApiKey> builder)
        {
            builder.ToTable("ApiKey", "merchants");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.KeyHash).IsCode(64)
                .IsRequired();

            builder.HasIndex(x => x.KeyHash)
                .IsUnique()
                .HasDatabaseName("UX_ApiKey_KeyHash");

            builder.Property(x => x.Prefix).IsCode(12)
                .IsRequired();

            builder.HasOne<Merchant>()
                .WithMany()
                .HasForeignKey(x => x.MerchantId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_ApiKey_Merchant");
        }
    }
}
