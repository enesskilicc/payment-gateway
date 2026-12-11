namespace PSP.DOMAIN.Models;

public class PaymentCustomer
{
    public Guid Id { get; private set; }
    public Guid PaymentId { get; private set; }
    public Guid MerchantId { get;private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public string Email { get; private set; }
    public string PhoneNumber { get; private set; }
    public string IpAddress { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public PaymentCustomer(Guid paymentId, Guid merchantId, string firstName, string lastName, string email, string phoneNumber, string ipAddress)
    {
        Id = Guid.NewGuid();
        PaymentId = paymentId;
        MerchantId = merchantId;
        FirstName = firstName;
        LastName = lastName;
        Email = email;
        PhoneNumber = phoneNumber;
        IpAddress = ipAddress;
        CreatedAt = DateTimeOffset.UtcNow;
    }
}