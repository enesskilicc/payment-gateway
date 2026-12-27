using PSP.CONTRACTS.Merchants;
using PSP.DOMAIN.Models;

namespace PSP.APPLICATION.Merchants;

internal static class MerchantDetailsMapping
{
    public static MerchantDetailsResponse ToResponse(this MerchantDetails details) =>
        new(details.MerchantId, details.LegalName, details.Email, details.Phone, details.Mcc, details.AddressLine,
            details.District, details.City, details.PostalCode, details.CountryCode, details.CreatedAt, details.UpdatedAt);
}
