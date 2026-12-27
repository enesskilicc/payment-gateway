using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.Idempotency;

namespace PSP.APPLICATION.Idempotency;

public sealed class BeginIdempotentRequestOperation : IOperation<BeginIdempotentRequestRequest, BeginIdempotentRequestResponse>
{
    private readonly IIdempotencyRepository _idempotencyRepository;
    private readonly CurrentMerchant _currentMerchant;
    private readonly TimeProvider _timeProvider;

    public BeginIdempotentRequestOperation(IIdempotencyRepository idempotencyRepository, CurrentMerchant currentMerchant,
        TimeProvider timeProvider)
    {
        _idempotencyRepository = idempotencyRepository;
        _currentMerchant = currentMerchant;
        _timeProvider = timeProvider;
    }

    public async Task<BeginIdempotentRequestResponse?> ExecuteAsync(BeginIdempotentRequestRequest request,
        CancellationToken cancellationToken)
    {
        var merchantId = _currentMerchant.RequiredId;
        var now = _timeProvider.GetUtcNow();
        var existing = await _idempotencyRepository.GetAsync(merchantId, request.Key, cancellationToken);

        if (existing is not null && existing.ExpiresAt <= now)
        {
            await _idempotencyRepository.DeleteAsync(existing.Id, cancellationToken);
            existing = null;
        }

        if (existing is null)
        {
            var record = new IdempotencyRecord(merchantId, request.Key, request.RequestHash, now);

            if (await _idempotencyRepository.TryAddAsync(record, cancellationToken))
                return new BeginIdempotentRequestResponse(IdempotencyOutcome.Acquired, record.Id);

            existing = await _idempotencyRepository.GetAsync(merchantId, request.Key, cancellationToken);
        }

        if (existing is null)
            return new BeginIdempotentRequestResponse(IdempotencyOutcome.InProgress);

        if (existing.RequestHash != request.RequestHash)
            return new BeginIdempotentRequestResponse(IdempotencyOutcome.KeyReused);

        if (existing.Status == IdempotencyStatus.InProgress)
            return new BeginIdempotentRequestResponse(IdempotencyOutcome.InProgress);

        return new BeginIdempotentRequestResponse(IdempotencyOutcome.Completed, existing.Id,
            existing.ResponseStatusCode, existing.ResponseBody);
    }
}
