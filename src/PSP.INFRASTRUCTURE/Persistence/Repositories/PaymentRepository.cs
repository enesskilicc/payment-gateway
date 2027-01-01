using Microsoft.EntityFrameworkCore;
using PSP.APPLICATION.Abstractions;
using PSP.DOMAIN.Enums;
using PSP.DOMAIN.Models;

namespace PSP.INFRASTRUCTURE.Persistence.Repositories
{
    public sealed class PaymentRepository : IPaymentRepository
    {
        private readonly PspDbContext _context;

        public PaymentRepository(PspDbContext context)
        {
            _context = context;
        }

        public Task AddAsync(Payment payment, CancellationToken cancellationToken)
        {
            _context.Payments.Add(payment);
            return Task.CompletedTask;
        }

        public Task<Payment?> GetByIdAsync(Guid id, Guid merchantId, CancellationToken cancellationToken)
        {
            return _context.Payments.FirstOrDefaultAsync(x => x.Id == id && x.MerchantId == merchantId,
                cancellationToken);
        }

        public async Task<(List<Payment> Items, int TotalCount)> GetByMerchantAsync(Guid merchantId,
            PaymentStatus? status,
            string? merchantOrderId, int page, int pageSize, CancellationToken cancellationToken)
        {
            var query = _context.Payments.AsNoTracking().Where(x => x.MerchantId == merchantId);

            if (status is not null)
                query = query.Where(x => x.Status == status);

            if (merchantOrderId is not null)
                query = query.Where(x => x.MerchantOrderId == merchantOrderId);

            int count = await query.CountAsync(cancellationToken);

            List<Payment> list = await query
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);


            return (list, count);
        }

        public Task<Payment?> GetWithAttemptsAsync(Guid id, Guid merchantId, CancellationToken cancellationToken)
        {
            return _context.Payments.Include(x => x.PaymentAttempts)
                .FirstOrDefaultAsync(x => x.Id == id && x.MerchantId == merchantId, cancellationToken);
        }

        public Task AddTransactionAsync(Transaction transaction, CancellationToken cancellationToken)
        {
            _context.Transactions.Add(transaction);
            return Task.CompletedTask;
        }

        public Task<Transaction?> GetTransactionAsync(Guid id, CancellationToken cancellationToken)
        {
            return _context.Transactions.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        }

        public Task<Payment?> GetByAttemptIdAsync(Guid attemptId, Guid merchantId, CancellationToken cancellationToken)
        {
            return _context.Payments.Include(x => x.PaymentAttempts)
                .FirstOrDefaultAsync(x => x.PaymentAttempts.Any(a => a.Id == attemptId)
                                          && x.MerchantId == merchantId, cancellationToken);
        }
    }
}