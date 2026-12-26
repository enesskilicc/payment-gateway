using PSP.DOMAIN.Enums;
using PSP.DOMAIN.Exceptions;

namespace PSP.DOMAIN.Models
{
    public class Merchant
    {
        public Guid Id { get; private set; }
        public string Name { get; private set; }
        public MerchantStatus Status { get; private set; }
        public DateTimeOffset CreatedAt { get; private set; }
        public MerchantDetails? Details { get; private set; }


        private Merchant() { }

        public Merchant(string name, DateTimeOffset now)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new DomainValidationException(DomainErrorCodes.InvalidMerchantName, "Merchant ismi geçersiz!");

            if (name.Length > 100)
                throw new DomainValidationException(DomainErrorCodes.InvalidMerchantName, "Merchant ismi çok uzun!");

            Id = Guid.CreateVersion7();
            Name = name;
            Status = MerchantStatus.Active;
            CreatedAt = now;
        }

        public void Suspend()
        {
            if (Status != MerchantStatus.Active)
                throw new DomainConflictException(DomainErrorCodes.MerchantNotActive,
                    "Aktif olmayan merchant askıya alınamaz!");

            Status = MerchantStatus.Suspended;
        }

        public void Activate()
        {
            if (Status != MerchantStatus.Suspended)
                throw new DomainConflictException(DomainErrorCodes.MerchantNotSuspended,
                    "Askıya alınmamış merchant aktif edilemez!");

            Status = MerchantStatus.Active;
        }

        public void Delete()
        {
            if (Status == MerchantStatus.Deleted)
                throw new DomainConflictException(DomainErrorCodes.MerchantAlreadyDeleted,
                    "Bu merchant zaten silinmiş!");

            Status = MerchantStatus.Deleted;
        }

        public void EnsureActive()
        {
            if (Status != MerchantStatus.Active)
                throw new DomainConflictException(DomainErrorCodes.MerchantNotActive, "Merchant aktif değil!");
        }

        public void UpdateDetails(string legalName, string email, string phone, string mcc,
            string addressLine, string district, string city, string postalCode, string countryCode,
            DateTimeOffset now)
        {
            if (Status == MerchantStatus.Deleted)
                throw new DomainConflictException(DomainErrorCodes.MerchantAlreadyDeleted, "Silinmiş merchant'ın bilgileri güncellenemez!");
            if (Details is null)
                Details = new MerchantDetails(Id, legalName, email, phone, mcc, addressLine, district, city,
                    postalCode,
                    countryCode, now);
            else
                Details.Update(legalName, email, phone, mcc, addressLine, district, city, postalCode,
                    countryCode, now);
        }
    }
}