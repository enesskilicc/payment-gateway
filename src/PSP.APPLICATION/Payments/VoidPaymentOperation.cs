using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.Payments;

namespace PSP.APPLICATION.Payments;

public sealed class VoidPaymentOperation : IOperation<VoidPaymentRequest, PaymentResponse>
{
    private readonly PaymentService _paymentService;
    private readonly CurrentMerchant _currentMerchant;

    public VoidPaymentOperation(PaymentService paymentService, CurrentMerchant currentMerchant)
    {
        _paymentService = paymentService;
        _currentMerchant = currentMerchant;
    }

    public async Task<PaymentResponse?> ExecuteAsync(VoidPaymentRequest request, CancellationToken cancellationToken) =>
        await _paymentService.VoidAsync(request.PaymentId, _currentMerchant.RequiredId, cancellationToken);
}
