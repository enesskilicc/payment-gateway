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
            builder.ToTable("IdempotencyRecord", "platform", table =>
                table.HasCheckConstraint("CK_IdempotencyRecord_ResponseBody", "ISJSON([ResponseBody]) = 1"));

            builder.HasKey(x => x.Id);

            builder.HasIndex(x => new { x.MerchantId, x.Key }).IsUnique()
                .HasDatabaseName("UX_IdempotencyRecord_MerchantId_IdempotencyKey");

            builder.Property(x => x.Key).HasColumnName("IdempotencyKey").IsCode(255).IsRequired();

            builder.Property(x => x.RequestHash).IsCode(64).IsRequired();

            builder.Property(x => x.Status).IsStatus();

            builder.Property(x => x.ResponseBody).HasColumnType("nvarchar(max)");
        }
    }
}
