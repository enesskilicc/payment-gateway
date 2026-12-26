using System.ComponentModel.DataAnnotations;
using PSP.DOMAIN.Enums;

namespace PSP.APPLICATION.Payments;

public sealed record ListPaymentsRequest
{
    [Range(1,100000)]
    public int Page { get; init; } = 1;
    [Range(1,100)]
    public int PageSize { get; init; } = 20;
    public PaymentStatus? Status { get; init; }
    public string? MerchantOrderId { get; init; }
}