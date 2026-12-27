using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.Payments;

namespace PSP.APPLICATION.Payments;

public sealed class RefundPaymentOperation : IOperation<RefundPaymentRequest, PaymentResponse>
{
    private readonly PaymentService _paymentService;
    private readonly CurrentMerchant _currentMerchant;

    public RefundPaymentOperation(PaymentService paymentService, CurrentMerchant currentMerchant)
    {
        _paymentService = paymentService;
        _currentMerchant = currentMerchant;
    }

    public async Task<PaymentResponse?> ExecuteAsync(RefundPaymentRequest request, CancellationToken cancellationToken) =>
        await _paymentService.RefundAsync(request.PaymentId, _currentMerchant.RequiredId, request.Amount, cancellationToken);
}
