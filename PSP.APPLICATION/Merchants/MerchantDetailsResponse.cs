using PSP.DOMAIN.Models;

namespace PSP.APPLICATION.Merchants;

public sealed record MerchantDetailsResponse(
    Guid MerchantId,
    string LegalName, 
    string Email,
    string Phone,
    string Mcc,
    string AddressLine,
    string District,
    string City,
    string PostalCode,
    string CountryCode,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static MerchantDetailsResponse FromDomain(MerchantDetails merchantDetails)
    {
        return new MerchantDetailsResponse(merchantDetails.MerchantId, merchantDetails.LegalName, merchantDetails.Email,
            merchantDetails.Phone, merchantDetails.Mcc, merchantDetails.AddressLine, merchantDetails.District,
            merchantDetails.City, merchantDetails.PostalCode, merchantDetails.CountryCode, merchantDetails.CreatedAt,
            merchantDetails.UpdatedAt);
    }
}