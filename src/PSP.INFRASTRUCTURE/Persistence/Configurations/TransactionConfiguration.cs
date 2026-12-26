using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PSP.DOMAIN.Models;

namespace PSP.INFRASTRUCTURE.Persistence.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("BankTransaction", "payments");
        builder.HasKey(x => x.Id).IsClustered(false);

        builder.Property<long>("Seq").UseIdentityColumn();
        builder.HasIndex("Seq").IsUnique().IsClustered()
            .HasDatabaseName("UX_BankTransaction_Seq");

        builder.OwnsMoney(x => x.Amount, "Amount", "Currency");

        builder.Property(x => x.TransactionType).IsStatus();

        builder.Property(x => x.Status).IsStatus();

        // Standart uzunluklar: STAN 6, RRN 12, onay kodu 6, cevap kodu 2. Sınırlar bilerek geniş:
        // banka onayladıktan sonra "değer uzun" diye kayıt reddedilirse para çekilir ama kaydı olmaz.
        builder.Property(x => x.Stan).IsCode(20);
        builder.Property(x => x.Rrn).IsCode(50);
        builder.Property(x => x.AuthCode).IsCode(20);
        builder.Property(x => x.ResponseCode).IsCode(50);
        builder.Property(x => x.ResponseMessage).HasMaxLength(500);
        builder.Property(x => x.ProviderReference).IsCode(100);
        builder.Property(x => x.ProviderTransactionId).IsCode(100);

        builder.HasOne<PaymentAttempt>()
            .WithMany()
            .HasForeignKey(x => x.PaymentAttemptId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_BankTransaction_PaymentAttempt");

        // Tablonun kendisine bağ: iade hangi tahsilata, tahsilat hangi provizyona ait
        builder.HasOne<Transaction>()
            .WithMany()
            .HasForeignKey(x => x.ParentTransactionId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_BankTransaction_ParentTransaction");
    }
}