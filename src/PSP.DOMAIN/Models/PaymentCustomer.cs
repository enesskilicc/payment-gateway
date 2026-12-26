using PSP.DOMAIN.Exceptions;

namespace PSP.DOMAIN.Models;

public class PaymentCustomer
{
    public Guid Id { get; private set; }
    public Guid PaymentId { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public string Email { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string? IpAddress { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    private PaymentCustomer() { }
    public PaymentCustomer(Guid paymentId, string firstName, string lastName, string email, string? phoneNumber, string? ipAddress, DateTimeOffset now)
    {
        Id = Guid.CreateVersion7();
        PaymentId = paymentId;
        FirstName = Guard.Required(firstName,100,DomainErrorCodes.InvalidFirstName,"Müşteri adı geçersiz!");
        LastName = Guard.Required(lastName,100,DomainErrorCodes.InvalidLastName,"Müşteri soyadı geçersiz!");
        Email = Guard.Required(email,254,DomainErrorCodes.InvalidCustomerEmail,"Müşteri e-posta adresi geçersiz!");
        PhoneNumber = Guard.Optional(phoneNumber,20,DomainErrorCodes.InvalidCustomerPhone,"Müşteri telefon numarası geçersiz!");
        IpAddress = Guard.Optional(ipAddress,45,DomainErrorCodes.InvalidCustomerIpAddress,"Müşteri ip adresi geçersiz!");
        CreatedAt = now;
    }
}