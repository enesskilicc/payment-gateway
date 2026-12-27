using System.ComponentModel.DataAnnotations;

namespace PSP.CONTRACTS.Merchants;

public sealed record UpdateMerchantDetailsRequest(
    string LegalName,
    [EmailAddress] string Email,
    string Phone,
    string Mcc,
    string AddressLine,
    string District,
    string City,
    string PostalCode,
    string CountryCode);
