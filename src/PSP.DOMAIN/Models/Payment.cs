using PSP.DOMAIN.Enums;
using PSP.DOMAIN.Exceptions;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace PSP.DOMAIN.Models
{
    public partial class Payment
    {
        public Guid Id { get; private set; }
        public Guid MerchantId { get; private set; }
        public Money Amount { get; private set; }
        public PaymentStatus Status { get; private set; }
        public DateTimeOffset CreatedAt { get; private set; }
        public Money CapturedAmount { get; private set; }
        public Money RefundedAmount { get; private set; } = default!;
        public string MerchantOrderId { get; private set; } = default!;
        public CaptureMethod CaptureMethod { get; private set; }
        public string? Description { get; private set; }
        public PaymentChannel PaymentChannel { get; private set; }
        public Money AuthorizedAmount { get; private set; }

        public DateTimeOffset ExpiresAt { get; private set; }

        public byte[] RowVersion { get; private set; } = [];

        public PaymentCustomer? Customer { get; private set; }

        private readonly List<PaymentItem> _items = [];
        public IReadOnlyCollection<PaymentItem> Items => _items;

        private readonly List<PaymentAddress> _addresses = [];
        public IReadOnlyCollection<PaymentAddress> Addresses => _addresses;

        private readonly List<PaymentAttempt> _paymentAttempts = [];

        public IReadOnlyCollection<PaymentAttempt> PaymentAttempts => _paymentAttempts;


        private Payment()
        {
        }

        public Payment(Guid merchantId, Money amount, string merchantOrderId, CaptureMethod captureMethod,
            PaymentChannel paymentChannel, DateTimeOffset now, string? description = null)
        {
            if (amount is null)
                throw new ArgumentNullException(nameof(amount), "Tutar bilgisi eksik!");
            if (amount.Amount <= 0)
                throw new DomainValidationException(DomainErrorCodes.InvalidAmount, "Tutar bilgisi hatalı!");

            VerifyMerchantOrderId(merchantOrderId);

            var cleanDescription = Guard.Optional(description, 255, DomainErrorCodes.InvalidDescription,
                "Açıklama metni en fazla 255 karakter olabilir!");

            Id = Guid.CreateVersion7();
            MerchantId = merchantId;
            Amount = amount;
            Status = PaymentStatus.Pending;
            CreatedAt = now;
            CapturedAmount = new Money(0, amount.Currency);
            RefundedAmount = new Money(0, amount.Currency);
            MerchantOrderId = merchantOrderId;
            CaptureMethod = captureMethod;
            Description = cleanDescription;
            PaymentChannel = paymentChannel;
            AuthorizedAmount = new Money(0, amount.Currency);
            ExpiresAt = CreatedAt.AddHours(1);
        }

        public void Authorize()
        {
            if (Status != PaymentStatus.Pending)
                throw new DomainConflictException(DomainErrorCodes.PaymentNotAuthorizable,
                    "İşlem otorizasyon için uygun değil!");

            AuthorizedAmount = Amount with { };
            Status = PaymentStatus.Authorized;
        }

        public void StartProcessing(DateTimeOffset now)
        {
            EnsureConfirmable(now);
            Status = PaymentStatus.Processing;
        }

        public void CompleteSale()
        {
            if (Status != PaymentStatus.Processing)
                throw new DomainConflictException(DomainErrorCodes.PaymentNotCapturable,
                    "İşlem sale için uygun değil!");

            AuthorizedAmount = Amount with { };
            CapturedAmount = Amount with { };

            Status = PaymentStatus.Captured;
        }

        public void Capture(Money amount)
        {
            EnsureCapturable(amount);

            CapturedAmount = amount;
            Status = PaymentStatus.Captured;
        }

        public void Void()
        {
            EnsureVoidable();

            Status = PaymentStatus.Voided;
        }

        public void Refund(Money amount)
        {
            EnsureRefundable(amount);

            RefundedAmount = RefundedAmount.Add(amount);

            if (RefundedAmount == CapturedAmount)
                Status = PaymentStatus.Refunded;
            else
                Status = PaymentStatus.PartiallyRefunded;
        }

        public void Fail()
        {
            if (Status != PaymentStatus.Pending && Status != PaymentStatus.Processing)
                throw new DomainConflictException(DomainErrorCodes.PaymentAlreadyProcessed, "İşlem zaten başlamış!");

            Status = PaymentStatus.Failed;
        }


        public void EnsureConfirmable(DateTimeOffset now)
        {
            if (Status == PaymentStatus.Expired)
                throw new DomainConflictException(DomainErrorCodes.PaymentExpired, "Ödeme süresi dolmuş!");

            if (Status != PaymentStatus.Pending)
                throw new DomainConflictException(DomainErrorCodes.PaymentNotAuthorizable,
                    "Onaya uygun olmayan işlem!");

            if (ExpiresAt < now)
                throw new DomainConflictException(DomainErrorCodes.PaymentExpired, "Ödeme süresi dolmuş!");
        }

        [GeneratedRegex(@"^[A-Za-z0-9]+([-_.\/#][A-Za-z0-9]+)*$")]
        private static partial Regex MerchantOrderIdRegex();

        private static void VerifyMerchantOrderId(string merchantOrderId)
        {
            if (string.IsNullOrWhiteSpace(merchantOrderId))
                throw new DomainValidationException(
                    DomainErrorCodes.InvalidMerchantOrderId,
                    "Geçersiz sipariş numarası!");

            if (merchantOrderId.Length > 50)
                throw new DomainValidationException(
                    DomainErrorCodes.InvalidMerchantOrderId,
                    "Sipariş numarası uzunluğu geçersiz!");

            if (!MerchantOrderIdRegex().IsMatch(merchantOrderId))
                throw new DomainValidationException(
                    DomainErrorCodes.InvalidMerchantOrderId,
                    "Sipariş numarası formatı uygun değil!");
        }

        public void EnsureCapturable(Money amount)
        {
            if (amount is null)
                throw new ArgumentNullException(nameof(amount), "Tutar bilgisi eksik!");

            if (amount.Amount <= 0)
                throw new DomainValidationException(DomainErrorCodes.InvalidAmount, "Geçersiz tutar!");

            if (Status != PaymentStatus.Authorized)
                throw new DomainConflictException(DomainErrorCodes.PaymentNotCapturable,
                    "Yalnızca otorize edilmiş ödeme tahsil edilebilir!");

            if (amount.IsGreaterThan(Amount))
                throw new DomainValidationException(DomainErrorCodes.AmountExceedsAuthorized,
                    "Tahsil tutarı bloke edilen tutardan büyük olamaz!");
        }

        public void EnsureVoidable()
        {
            if (Status != PaymentStatus.Authorized)
                throw new DomainConflictException(DomainErrorCodes.PaymentNotVoidable,
                    "Yalnızca otorize edilmiş ödeme iptal edilebilir!");
        }

        public void EnsureRefundable(Money amount)
        {
            if (amount is null)
                throw new ArgumentNullException(nameof(amount), "Tutar bilgisi eksik!");

            if (amount.Amount <= 0)
                throw new DomainValidationException(DomainErrorCodes.InvalidAmount, "Geçersiz tutar!");

            if (Status != PaymentStatus.Captured && Status != PaymentStatus.PartiallyRefunded)
                throw new DomainConflictException(DomainErrorCodes.PaymentNotRefundable,
                    "Tahsil edilmemiş işlem iade edilemez!");

            if (amount.IsGreaterThan(RemainingRefundable))
                throw new DomainValidationException(DomainErrorCodes.AmountExceedsRefundable,
                    "İade edilecek tutar kalan iade tutarından büyük!");
        }

        public void SetCustomer(PaymentCustomer customer)
        {
            ArgumentNullException.ThrowIfNull(customer);
            Customer = customer;
        }

        public void AddItem(PaymentItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            _items.Add(item);
        }

        public void AddAddress(PaymentAddress address)
        {
            ArgumentNullException.ThrowIfNull(address);
            _addresses.Add(address);
        }

        public PaymentAttempt StartPaymentAttempt(PaymentMethod paymentMethod, DateTimeOffset now)
        {
            var attempt = new PaymentAttempt(Id, _paymentAttempts.Count + 1, paymentMethod, Amount, now);
            _paymentAttempts.Add(attempt);
            return attempt;
        }

        public bool IsExpired(DateTimeOffset now)
        {
            if (Status == PaymentStatus.Pending && ExpiresAt < now)
                return true;

            return false;
        }

        public void Expire(DateTimeOffset now)
        {
            if (!IsExpired(now))
                throw new DomainConflictException(DomainErrorCodes.PaymentNotExpired,
                    "Süresi dolmamış ödeme Expired yapılamaz!");

            Status = PaymentStatus.Expired;
        }

        public Money RemainingRefundable => CapturedAmount.Subtract(RefundedAmount);
    }
}