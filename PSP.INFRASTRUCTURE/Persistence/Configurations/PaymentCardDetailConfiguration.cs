using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PSP.DOMAIN.Models;

namespace PSP.INFRASTRUCTURE.Persistence.Configurations;

public class PaymentCardDetailConfiguration : IEntityTypeConfiguration<PaymentCardDetail>
{
    public void Configure(EntityTypeBuilder<PaymentCardDetail> builder)
    {
        builder.ToTable("payment_card_details");
        builder.HasKey(x => x.Id);

        builder.HasOne<PaymentAttempt>()
            .WithOne()
            .HasForeignKey<PaymentCardDetail>(x => x.PaymentAttemptId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}