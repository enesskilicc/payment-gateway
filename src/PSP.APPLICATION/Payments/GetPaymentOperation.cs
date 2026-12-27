using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.Payments;

namespace PSP.APPLICATION.Payments;

public sealed class GetPaymentOperation : IOperation<GetPaymentRequest, PaymentResponse>
{
    private readonly PaymentService _paymentService;
    private readonly CurrentMerchant _currentMerchant;

    public GetPaymentOperation(PaymentService paymentService, CurrentMerchant currentMerchant)
    {
        _paymentService = paymentService;
        _currentMerchant = currentMerchant;
    }

    public async Task<PaymentResponse?> ExecuteAsync(GetPaymentRequest request, CancellationToken cancellationToken) =>
        await _paymentService.GetByIdAsync(request.PaymentId, _currentMerchant.RequiredId, cancellationToken);
}
