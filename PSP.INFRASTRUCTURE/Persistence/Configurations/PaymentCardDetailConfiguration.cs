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

        builder.Property(x => x.CardBrand)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.MaskedCard).HasMaxLength(19).IsRequired();
        builder.Property(x => x.BinNumber).HasMaxLength(6).IsRequired();
        builder.Property(x => x.LastFourDigits).HasMaxLength(4).IsRequired();
        builder.Property(x => x.CardToken).HasMaxLength(100);
        builder.Property(x => x.CardType).HasMaxLength(20);
        builder.Property(x => x.CardFamily).HasMaxLength(50);
        builder.Property(x => x.CountryCode).HasMaxLength(2);

        builder.HasOne<PaymentAttempt>()
            .WithOne(x => x.CardDetail)
            .HasForeignKey<PaymentCardDetail>(x => x.PaymentAttemptId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}