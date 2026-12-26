using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PSP.DOMAIN.Models;

namespace PSP.INFRASTRUCTURE.Persistence.Configurations;

public class PaymentCardDetailConfiguration : IEntityTypeConfiguration<PaymentCardDetail>
{
    public void Configure(EntityTypeBuilder<PaymentCardDetail> builder)
    {
        builder.ToTable("PaymentCardDetail", "payments");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.CardBrand).IsStatus();

        builder.Property(x => x.MaskedCard).IsCode(19).IsRequired();
        builder.Property(x => x.BinNumber).IsCode(6).IsRequired();
        builder.Property(x => x.LastFourDigits).IsCode(4).IsRequired();
        builder.Property(x => x.CardToken).IsCode(100);
        builder.Property(x => x.CardType).HasMaxLength(20).IsUnicode(false);
        builder.Property(x => x.CardFamily).HasMaxLength(50);
        builder.Property(x => x.CountryCode).IsCode(2);

        builder.HasOne<PaymentAttempt>()
            .WithOne(x => x.CardDetail)
            .HasForeignKey<PaymentCardDetail>(x => x.PaymentAttemptId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_PaymentCardDetail_PaymentAttempt");

        builder.HasIndex(x => x.PaymentAttemptId).IsUnique()
            .HasDatabaseName("UX_PaymentCardDetail_PaymentAttemptId");
    }
}