using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.Payments;
using PSP.DOMAIN.Enums;
using PSP.DOMAIN.Models;

namespace PSP.APPLICATION.Payments;

public sealed class CompleteSaleOperation : IOperation<CompleteSaleRequest, PaymentResponse>
{
    private readonly CurrentMerchant _currentMerchant;
    private readonly IPaymentRepository _paymentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public CompleteSaleOperation(CurrentMerchant currentMerchant, IPaymentRepository paymentRepository,
        IUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _currentMerchant = currentMerchant;
        _paymentRepository = paymentRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<PaymentResponse?> ExecuteAsync(CompleteSaleRequest request, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();

        var transaction = await _paymentRepository.GetTransactionAsync(request.TransactionId, cancellationToken);

        if (transaction is null)
            return null;

        var payment = await _paymentRepository.GetByAttemptIdAsync(transaction.PaymentAttemptId,
            _currentMerchant.RequiredId, cancellationToken);

        if (payment is null)
            return null;

        if (transaction.Status != TransactionStatus.Pending)
            return payment.ToResponse();

        var attempt = payment.PaymentAttempts.Single(x => x.Id == transaction.PaymentAttemptId);

        var providerResponse = new ProviderResponse(
            providerReference: null,
            providerTransactionId: request.BankTransactionId,
            authCode: request.AuthCode,
            rrn: request.Rrn,
            stan: null,
            responseCode: request.ResponseCode,
            responseMessage: request.ResponseMessage);

        if (request.Approved)
        {
            transaction.Succeed(providerResponse, now);
            attempt.Succeed(now);
            payment.CompleteSale();
        }
        else
        {
            transaction.Fail(providerResponse, now);
            attempt.Fail(request.ResponseCode ?? "unknown", request.ResponseMessage ?? "Banka sebep bildirmedi", now);
            payment.Fail();
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return payment.ToResponse();

    }
}