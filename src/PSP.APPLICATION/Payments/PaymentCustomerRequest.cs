using System.ComponentModel.DataAnnotations;

namespace PSP.APPLICATION.Payments;

public sealed record PaymentCustomerRequest
{
    public string? MerchantCustomerId { get; init; }
    public string FirstName { get; init; } = null!;
    public string LastName { get; init; }= null!;
    [EmailAddress]
    public string Email { get; init; }= null!;
    public string? PhoneNumber { get; init; }
    public string? IpAddress { get; init; }
}