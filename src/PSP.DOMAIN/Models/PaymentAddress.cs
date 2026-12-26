using PSP.DOMAIN.Enums;
using PSP.DOMAIN.Exceptions;

namespace PSP.DOMAIN.Models;

public class PaymentAddress
{
    public Guid Id { get; private set; }
    public Guid PaymentId { get; private set; }
    public AddressType AddressType { get; private set; }
    public string ContactName { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string AddressLine1 { get; private set; }
    public string? AddressLine2 { get; private set; }
    public string? District { get; private set; }
    public string City { get; private set; }
    public string? State { get; private set; }
    public string CountryCode { get; private set; }
    public string? PostalCode { get; private set; }
    
    private PaymentAddress(){}
    public PaymentAddress(Guid paymentId, AddressType addressType, string contactName, string? phoneNumber,
        string addressLine1, string? addressLine2, string? district, string city, string? state, string countryCode,
        string? postalCode)
    {
        Id = Guid.CreateVersion7();
        PaymentId = paymentId;
        AddressType = addressType;
        ContactName = Guard.Required(contactName,200,DomainErrorCodes.InvalidContactName,"Müşteri kontak bilgisi geçersiz!");
        PhoneNumber = Guard.Optional(phoneNumber,20,DomainErrorCodes.InvalidCustomerPhone,"Müşteri telefon numarası geçersiz!");
        AddressLine1 = Guard.Required(addressLine1,255,DomainErrorCodes.InvalidCustomerAddressLine,"Müşteri adresi geçersiz!");
        AddressLine2 = Guard.Optional(addressLine2,255,DomainErrorCodes.InvalidCustomerAddressLine,"Müşteri adres 2 geçersiz!");
        District = Guard.Optional(district,100,DomainErrorCodes.InvalidCustomerDistrict,"Müşteri ilçe geçersiz!");
        City = Guard.Required(city,100,DomainErrorCodes.InvalidCustomerCity,"Müşteri şehir geçersiz!");
        State = Guard.Optional(state,100,DomainErrorCodes.InvalidCustomerState,"Müşteri eyalet/bölge geçersiz!");
        CountryCode = Guard.CountryCode(countryCode,DomainErrorCodes.InvalidCustomerCountryCode,"Müşteri ülke kodu geçersiz!");
        PostalCode = Guard.Optional(postalCode,10,DomainErrorCodes.InvalidCustomerPostalCode,"Müşteri posta kodu geçersiz!");
    }
}