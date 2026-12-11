using Microsoft.EntityFrameworkCore;
using PSP.APPLICATION.Abstractions;
using PSP.APPLICATION.Payments;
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
            return _context.Payments.FirstOrDefaultAsync(x=>x.Id == id && x.MerchantId == merchantId,cancellationToken);
        }

        public async Task<(List<Payment> Items, int TotalCount)> GetByMerchantAsync(Guid merchantId, ListPaymentsRequest request, CancellationToken cancellationToken)
        {
            var query = _context.Payments.AsNoTracking().Where(x=>x.MerchantId == merchantId);
            
            if(request.Status is not null)
                query = query.Where(x=>x.Status == request.Status);

            if (request.MerchantOrderId is not null)
                query = query.Where(x => x.MerchantOrderId == request.MerchantOrderId);
            
            int count = await query.CountAsync(cancellationToken);
            
            List<Payment> list = await query
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.Id)
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync(cancellationToken);

            
            return (list, count);
            
        }
    }
}
