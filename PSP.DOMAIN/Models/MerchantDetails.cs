using System.Text.RegularExpressions;
using PSP.DOMAIN.Exceptions;

namespace PSP.DOMAIN.Models;

public partial class MerchantDetails
{
    public Guid MerchantId { get; private set; }
    public string LegalName { get; private set; }
    public string Email { get; private set; }
    public string Phone { get; private set; }
    public string Mcc { get; private set; }
    public string AddressLine { get; private set; }
    public string District { get; private set; }
    public string City { get; private set; }
    public string PostalCode { get; private set; }
    public string CountryCode { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }


    private MerchantDetails()
    {
    }

    public MerchantDetails(Guid merchantId, string legalName, string email, string phone, string mcc,
        string addressLine, string district, string city, string postalCode, string countryCode)
    {
        MerchantId = merchantId;
        CreatedAt = DateTimeOffset.UtcNow;

        Update(legalName, email, phone, mcc, addressLine, district, city, postalCode, countryCode);
    }


    public void Update(string legalName, string email, string phone, string mcc,
        string addressLine, string district, string city, string postalCode, string countryCode)
    {
        string cleanLegalName = Required(legalName, 200, DomainErrorCodes.InvalidMerchantLegalName,
            "Ticari unvan boş olamaz ve en fazla 200 karakter olabilir.");

        string cleanEmail = Required(email, 254, DomainErrorCodes.InvalidMerchantEmail,
            "Email boş olamaz ve en fazla 254 karakter olabilir.");

        string cleanPhone = VerifyPhone(phone);

        string cleanMcc = VerifyMcc(mcc);

        string cleanAddressLine = Required(addressLine, 500, DomainErrorCodes.InvalidMerchantAddressLine,
            "Adres boş olamaz ve en fazla 500 karakter olabilir.");

        string cleanDistrict = Required(district, 100, DomainErrorCodes.InvalidMerchantDistrict,
            "İlçe boş olamaz ve en fazla 100 karakter olabilir.");

        string cleanCity = Required(city, 100, DomainErrorCodes.InvalidMerchantCity,
            "İl boş olamaz ve en fazla 100 karakter olabilir.");

        string cleanPostalCode = Required(postalCode, 10, DomainErrorCodes.InvalidMerchantPostalCode,
            "Posta kodu boş olamaz ve en fazla 10 karakter olabilir.");

        string cleanCountryCode = VerifyCountryCode(countryCode);


        LegalName = cleanLegalName;
        Email = cleanEmail;
        Phone = cleanPhone;
        Mcc = cleanMcc;
        AddressLine = cleanAddressLine;
        District = cleanDistrict;
        City = cleanCity;
        PostalCode = cleanPostalCode;
        CountryCode = cleanCountryCode;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    [GeneratedRegex(@"^[0-9]{4}$")]
    private static partial Regex MccRegex();

    private static string VerifyMcc(string mcc)
    {
        if (string.IsNullOrWhiteSpace(mcc))
            throw new DomainValidationException(DomainErrorCodes.InvalidMerchantMcc,
                "Merchant kategori kodu (MCC) geçersiz!");

        var trimmedMcc = mcc.Trim();

        if (!MccRegex().IsMatch(trimmedMcc))
            throw new DomainValidationException(DomainErrorCodes.InvalidMerchantMcc,
                "Merchant kategori kodu (MCC) geçersiz!");

        return trimmedMcc;
    }

    [GeneratedRegex(@"^[A-Z]{2}$")]
    private static partial Regex CountryCodeRegex();

    private static string VerifyCountryCode(string countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
            throw new DomainValidationException(DomainErrorCodes.InvalidMerchantCountryCode,
                "Merchant ülke kodu geçersiz!");

        var trimmedCountryCode = countryCode.Trim().ToUpperInvariant();

        if (!CountryCodeRegex().IsMatch(trimmedCountryCode))
            throw new DomainValidationException(DomainErrorCodes.InvalidMerchantCountryCode,
                "Merchant ülke kodu geçersiz!");

        return trimmedCountryCode;
    }

    [GeneratedRegex(@"^\+[0-9]{8,15}$")]
    private static partial Regex PhoneRegex();

    private static string VerifyPhone(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            throw new DomainValidationException(DomainErrorCodes.InvalidMerchantPhone,
                "Merchant telefon numarası geçersiz!");

        var trimmedPhone = phone.Trim();

        if (!PhoneRegex().IsMatch(trimmedPhone))
            throw new DomainValidationException(DomainErrorCodes.InvalidMerchantPhone,
                "Merchant telefon numarası geçersiz!");

        return trimmedPhone;
    }

    private static string Required(string value, int maxLength, string errorCode, string errorMessage)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainValidationException(errorCode,
                errorMessage);

        var trimmedValue = value.Trim();

        if (trimmedValue.Length > maxLength)
            throw new DomainValidationException(errorCode,
                errorMessage);

        return trimmedValue;
    }
}