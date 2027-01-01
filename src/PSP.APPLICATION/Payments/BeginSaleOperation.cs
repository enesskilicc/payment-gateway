using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.Payments;
using PSP.DOMAIN.Enums;
using PSP.DOMAIN.Models;

namespace PSP.APPLICATION.Payments;

public sealed class BeginSaleOperation : IOperation<BeginSaleRequest, BeginSaleResponse>
{
    private readonly CurrentMerchant _currentMerchant;
    private readonly IPaymentRepository _paymentRepository;
    private readonly IMerchantRepository _merchantRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public BeginSaleOperation(CurrentMerchant currentMerchant, IPaymentRepository paymentRepository,
        IMerchantRepository merchantRepository, IUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _currentMerchant = currentMerchant;
        _paymentRepository = paymentRepository;
        _merchantRepository = merchantRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }


    public async Task<BeginSaleResponse?> ExecuteAsync(BeginSaleRequest request, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();

        var merchant = await _merchantRepository.GetByIdAsync(_currentMerchant.RequiredId, cancellationToken) ??
                       throw new InvalidOperationException(
                           $"Doğrulanmış merchant bulunamadı: {_currentMerchant.RequiredId}");


        merchant.EnsureActive();

        var payment = await _paymentRepository.GetWithAttemptsAsync(request.PaymentId, merchant.Id, cancellationToken);

        if (payment is null)
            return null;

        payment.StartProcessing(now);

        var lastAttempt = payment.PaymentAttempts.MaxBy(x => x.AttemptNumber) ??
                          throw new InvalidOperationException("Ödemenin denemesi yok!");

        var transaction = new Transaction(lastAttempt.Id, TransactionType.Sale, payment.Amount with { }, now);

        await _paymentRepository.AddTransactionAsync(transaction, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new BeginSaleResponse(transaction.Id, payment.Amount.Amount, payment.Amount.Currency);
    }
}