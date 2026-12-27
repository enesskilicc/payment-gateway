using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.Payments;

namespace PSP.APPLICATION.Payments;

public sealed class ConfirmPaymentOperation : IOperation<ConfirmPaymentRequest, PaymentResponse>
{
    private readonly PaymentService _paymentService;
    private readonly CurrentMerchant _currentMerchant;

    public ConfirmPaymentOperation(PaymentService paymentService, CurrentMerchant currentMerchant)
    {
        _paymentService = paymentService;
        _currentMerchant = currentMerchant;
    }

    public async Task<PaymentResponse?> ExecuteAsync(ConfirmPaymentRequest request, CancellationToken cancellationToken) =>
        await _paymentService.ConfirmAsync(request.PaymentId, _currentMerchant.RequiredId, cancellationToken);
}
