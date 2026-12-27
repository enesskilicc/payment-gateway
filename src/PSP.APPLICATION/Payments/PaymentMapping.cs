using PSP.CONTRACTS.Payments;
using PSP.DOMAIN.Models;

namespace PSP.APPLICATION.Payments;

internal static class PaymentMapping
{
    public static PaymentResponse ToResponse(this Payment payment) =>
        new(payment.Id, payment.Amount.Amount, payment.CapturedAmount.Amount, payment.RefundedAmount.Amount,
            payment.Amount.Currency, payment.Status.ToString(), payment.MerchantOrderId, payment.CreatedAt);

    public static TDomain ToDomain<TDomain>(this Enum value) where TDomain : struct, Enum =>
        Enum.Parse<TDomain>(value.ToString());
}
