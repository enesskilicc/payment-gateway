using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PSP.DOMAIN.Models;

namespace PSP.INFRASTRUCTURE.Persistence.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("transactions");
        builder.HasKey(x => x.Id);

        builder.OwnsOne(x => x.Amount, money =>
        {
            money.Property(x => x.Amount)
                .HasColumnName("amount");

            money.Property(x => x.Currency)
                .HasColumnName("currency")
                .HasMaxLength(3)
                .IsRequired();
        });

        builder.Property(x => x.TransactionType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        // Standart uzunluklar: STAN 6, RRN 12, onay kodu 6, cevap kodu 2. Sınırlar bilerek geniş:
        // banka onayladıktan sonra "değer uzun" diye kayıt reddedilirse para çekilir ama kaydı olmaz.
        builder.Property(x => x.Stan).HasMaxLength(20);
        builder.Property(x => x.Rrn).HasMaxLength(50);
        builder.Property(x => x.AuthCode).HasMaxLength(20);
        builder.Property(x => x.ResponseCode).HasMaxLength(50);
        builder.Property(x => x.ResponseMessage).HasMaxLength(500);
        builder.Property(x => x.ProviderReference).HasMaxLength(100);
        builder.Property(x => x.ProviderTransactionId).HasMaxLength(100);

        builder.HasOne<PaymentAttempt>()
            .WithMany()
            .HasForeignKey(x => x.PaymentAttemptId)
            .OnDelete(DeleteBehavior.Restrict);

        // Tablonun kendisine bağ: iade hangi tahsilata, tahsilat hangi provizyona ait
        builder.HasOne<Transaction>()
            .WithMany()
            .HasForeignKey(x => x.ParentTransactionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}