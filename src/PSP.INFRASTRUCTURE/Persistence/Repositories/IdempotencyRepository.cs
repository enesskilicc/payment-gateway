using Microsoft.EntityFrameworkCore;
using PSP.APPLICATION.Abstractions;
using PSP.APPLICATION.Idempotency;
using System;
using System.Collections.Generic;
using System.Text;

namespace PSP.INFRASTRUCTURE.Persistence.Repositories
{
    public sealed class IdempotencyRepository : IIdempotencyRepository
    {
        private readonly PspDbContext _context;

        public IdempotencyRepository(PspDbContext context)
        {
            _context = context;
        }

        public Task AddAsync(IdempotencyRecord record, CancellationToken cancellationToken)
        {
            _context.IdempotencyRecords.Add(record);
            return Task.CompletedTask;
        }

        public Task<IdempotencyRecord?> GetAsync(Guid merchantId, string key, CancellationToken cancellationToken)
        {
            return _context.IdempotencyRecords.FirstOrDefaultAsync(x=>x.MerchantId == merchantId && x.Key == key,cancellationToken);
        }

        public void Remove(IdempotencyRecord record)
        {
            _context.IdempotencyRecords.Remove(record);
        }

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken)
        {
            return _context.IdempotencyRecords.Where(x=>x.Id == id).ExecuteDeleteAsync(cancellationToken);
        }
    }
}
