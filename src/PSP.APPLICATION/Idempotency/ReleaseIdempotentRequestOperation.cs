using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.Idempotency;

namespace PSP.APPLICATION.Idempotency;

public sealed class ReleaseIdempotentRequestOperation
    : IOperation<ReleaseIdempotentRequestRequest, ReleaseIdempotentRequestResponse>
{
    private readonly IIdempotencyRepository _idempotencyRepository;
    private readonly CurrentMerchant _currentMerchant;

    public ReleaseIdempotentRequestOperation(IIdempotencyRepository idempotencyRepository, CurrentMerchant currentMerchant)
    {
        _idempotencyRepository = idempotencyRepository;
        _currentMerchant = currentMerchant;
    }

    public async Task<ReleaseIdempotentRequestResponse?> ExecuteAsync(ReleaseIdempotentRequestRequest request,
        CancellationToken cancellationToken)
    {
        var record = await _idempotencyRepository.GetByIdAsync(request.RecordId, _currentMerchant.RequiredId, cancellationToken);

        if (record is not null)
            await _idempotencyRepository.DeleteAsync(record.Id, cancellationToken);

        return new ReleaseIdempotentRequestResponse(request.RecordId);
    }
}
