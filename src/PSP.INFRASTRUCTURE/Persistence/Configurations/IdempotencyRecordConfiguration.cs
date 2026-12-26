using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PSP.APPLICATION.Idempotency;
using System;
using System.Collections.Generic;
using System.Text;

namespace PSP.INFRASTRUCTURE.Persistence.Configurations
{
    public class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
    {
        public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
        {
            builder.ToTable("idempotency_records");

            builder.HasKey(x => x.Id);

            builder.HasIndex(x => new { x.MerchantId, x.Key }).IsUnique();

            builder.Property(x => x.Key).HasMaxLength(255).IsRequired();

            builder.Property(x => x.RequestHash).HasMaxLength(64).IsRequired();

            builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

            builder.Property(x => x.ResponseBody).HasColumnType("jsonb");
        }
    }
}
