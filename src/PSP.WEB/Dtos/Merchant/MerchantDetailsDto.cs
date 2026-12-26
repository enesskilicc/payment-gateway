namespace PSP.WEB.Dtos.Merchant;

public sealed record MerchantDetailsDto(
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
    DateTimeOffset UpdatedAt);