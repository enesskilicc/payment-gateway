using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS;
using PSP.CONTRACTS.Payments;

namespace PSP.APPLICATION.Payments;

public sealed class ListPaymentsOperation : IOperation<ListPaymentsRequest, PagedResponse<PaymentResponse>>
{
    private readonly PaymentService _paymentService;
    private readonly CurrentMerchant _currentMerchant;

    public ListPaymentsOperation(PaymentService paymentService, CurrentMerchant currentMerchant)
    {
        _paymentService = paymentService;
        _currentMerchant = currentMerchant;
    }

    public async Task<PagedResponse<PaymentResponse>?> ExecuteAsync(ListPaymentsRequest request, CancellationToken cancellationToken) =>
        await _paymentService.ListAsync(_currentMerchant.RequiredId, request, cancellationToken);
}
