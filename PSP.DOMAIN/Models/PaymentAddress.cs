using PSP.DOMAIN.Enums;

namespace PSP.DOMAIN.Models;

public class PaymentAddress
{
    public Guid Id { get; private set; }
    public Guid PaymentId { get; private set; }
    public AddressType AddressType { get; private set; }
    public string? ContactName { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string? AddressLine1 { get; private set; }
    public string? AddressLine2 { get; private set; }
    public string? District { get; private set; }
    public string? City { get; private set; }
    public string? State { get; private set; }
    public string? CountryCode { get; private set; }
    public string? PostalCode { get; private set; }
    
    
    public PaymentAddress(Guid paymentId, AddressType addressType, string contactName, string? phoneNumber,
        string? addressLine1, string? addressLine2, string? district, string? city, string? state, string? countryCode,
        string? postalCode)
    {
        Id = Guid.NewGuid();
        PaymentId = paymentId;
        AddressType = addressType;
        ContactName = contactName;
        PhoneNumber = phoneNumber;
        AddressLine1 = addressLine1;
        AddressLine2 = addressLine2;
        District = district;
        City = city;
        State = state;
        CountryCode = countryCode;
        PostalCode = postalCode;
    }
}