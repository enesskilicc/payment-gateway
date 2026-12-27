using Microsoft.EntityFrameworkCore;
using PSP.APPLICATION.Abstractions;
using PSP.APPLICATION.Idempotency;

namespace PSP.INFRASTRUCTURE.Persistence.Repositories
{
    public sealed class IdempotencyRepository : IIdempotencyRepository
    {
        private readonly PspDbContext _context;

        public IdempotencyRepository(PspDbContext context)
        {
            _context = context;
        }

        public async Task<bool> TryAddAsync(IdempotencyRecord record, CancellationToken cancellationToken)
        {
            _context.IdempotencyRecords.Add(record);

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                return true;
            }
            catch (DbUpdateException ex) when (ex.IsUniqueViolation())
            {
                _context.Entry(record).State = EntityState.Detached;
                return false;
            }
        }

        public Task<IdempotencyRecord?> GetAsync(Guid merchantId, string key, CancellationToken cancellationToken)
        {
            return _context.IdempotencyRecords.FirstOrDefaultAsync(x=>x.MerchantId == merchantId && x.Key == key,cancellationToken);
        }

        public Task<IdempotencyRecord?> GetByIdAsync(Guid id, Guid merchantId, CancellationToken cancellationToken)
        {
            return _context.IdempotencyRecords.FirstOrDefaultAsync(x=>x.Id == id && x.MerchantId == merchantId,cancellationToken);
        }

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken)
        {
            return _context.IdempotencyRecords.Where(x=>x.Id == id).ExecuteDeleteAsync(cancellationToken);
        }
    }
}
