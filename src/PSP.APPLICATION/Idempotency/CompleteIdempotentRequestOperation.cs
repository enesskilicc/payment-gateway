using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.Idempotency;

namespace PSP.APPLICATION.Idempotency;

public sealed class CompleteIdempotentRequestOperation
    : IOperation<CompleteIdempotentRequestRequest, CompleteIdempotentRequestResponse>
{
    private readonly IIdempotencyRepository _idempotencyRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly CurrentMerchant _currentMerchant;

    public CompleteIdempotentRequestOperation(IIdempotencyRepository idempotencyRepository, IUnitOfWork unitOfWork,
        CurrentMerchant currentMerchant)
    {
        _idempotencyRepository = idempotencyRepository;
        _unitOfWork = unitOfWork;
        _currentMerchant = currentMerchant;
    }

    public async Task<CompleteIdempotentRequestResponse?> ExecuteAsync(CompleteIdempotentRequestRequest request,
        CancellationToken cancellationToken)
    {
        var record = await _idempotencyRepository.GetByIdAsync(request.RecordId, _currentMerchant.RequiredId, cancellationToken);

        if (record is null)
            return null;

        record.Complete(request.ResponseStatusCode, request.ResponseBody);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new CompleteIdempotentRequestResponse(record.Id);
    }
}
