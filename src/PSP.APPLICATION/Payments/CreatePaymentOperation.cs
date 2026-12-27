using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.Payments;

namespace PSP.APPLICATION.Payments;

public sealed class CreatePaymentOperation : IOperation<CreatePaymentRequest, PaymentResponse>
{
    private readonly PaymentService _paymentService;
    private readonly CurrentMerchant _currentMerchant;

    public CreatePaymentOperation(PaymentService paymentService, CurrentMerchant currentMerchant)
    {
        _paymentService = paymentService;
        _currentMerchant = currentMerchant;
    }

    public async Task<PaymentResponse?> ExecuteAsync(CreatePaymentRequest request, CancellationToken cancellationToken) =>
        await _paymentService.CreateAsync(_currentMerchant.RequiredId, request, cancellationToken);
}
