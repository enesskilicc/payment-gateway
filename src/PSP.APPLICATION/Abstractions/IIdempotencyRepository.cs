using PSP.APPLICATION.Idempotency;
using System;
using System.Collections.Generic;
using System.Text;

namespace PSP.APPLICATION.Abstractions
{
    public interface IIdempotencyRepository
    {
        Task AddAsync(IdempotencyRecord record, CancellationToken cancellationToken);
        Task<IdempotencyRecord?> GetAsync(Guid merchantId, string key, CancellationToken cancellationToken);
        void Remove(IdempotencyRecord record);

        Task DeleteAsync(Guid id, CancellationToken cancellationToken);

    }
}
