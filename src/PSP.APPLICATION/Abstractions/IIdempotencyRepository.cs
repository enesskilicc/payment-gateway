using PSP.APPLICATION.Idempotency;

namespace PSP.APPLICATION.Abstractions
{
    public interface IIdempotencyRepository
    {
        Task<bool> TryAddAsync(IdempotencyRecord record, CancellationToken cancellationToken);
        Task<IdempotencyRecord?> GetAsync(Guid merchantId, string key, CancellationToken cancellationToken);
        Task<IdempotencyRecord?> GetByIdAsync(Guid id, Guid merchantId, CancellationToken cancellationToken);
        Task DeleteAsync(Guid id, CancellationToken cancellationToken);
    }
}
