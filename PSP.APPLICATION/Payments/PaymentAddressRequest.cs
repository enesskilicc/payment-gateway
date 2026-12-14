namespace PSP.APPLICATION.Payments;

public sealed record PaymentAddressRequest
{
    public string ContactName { get; init; } = null!;
    public string? PhoneNumber { get; init; }
    public string AddressLine1 { get; init; } = null!;
    public string? AddressLine2 { get; init; }
    public string? District { get; init; }
    public string City { get; init; } = null!;
    public string? State { get; init; }
    public string CountryCode { get; init; } = null!;
    public string? PostalCode { get; init; }
}