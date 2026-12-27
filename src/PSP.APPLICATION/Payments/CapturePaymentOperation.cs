using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.Payments;

namespace PSP.APPLICATION.Payments;

public sealed class CapturePaymentOperation : IOperation<CapturePaymentRequest, PaymentResponse>
{
    private readonly PaymentService _paymentService;
    private readonly CurrentMerchant _currentMerchant;

    public CapturePaymentOperation(PaymentService paymentService, CurrentMerchant currentMerchant)
    {
        _paymentService = paymentService;
        _currentMerchant = currentMerchant;
    }

    public async Task<PaymentResponse?> ExecuteAsync(CapturePaymentRequest request, CancellationToken cancellationToken) =>
        await _paymentService.CaptureAsync(request.PaymentId, _currentMerchant.RequiredId, request.Amount, cancellationToken);
}
