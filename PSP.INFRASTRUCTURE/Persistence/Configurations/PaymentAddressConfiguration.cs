using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PSP.DOMAIN.Models;

namespace PSP.INFRASTRUCTURE.Persistence.Configurations;

public class PaymentAddressConfiguration : IEntityTypeConfiguration<PaymentAddress>
{
    public void Configure(EntityTypeBuilder<PaymentAddress> builder)
    {
        builder.ToTable("payment_addresses");
        
        builder.HasKey(p => p.Id);
    }
}