using PSP.APPLICATION.Payments;
using PSP.DOMAIN.Models;

namespace PSP.APPLICATION.Abstractions
{
    public interface IPaymentRepository
    {
        Task AddAsync(Payment payment, CancellationToken cancellationToken);
        Task<Payment?> GetByIdAsync(Guid id, Guid merchantId, CancellationToken cancellationToken);
        Task<(List<Payment> Items, int TotalCount)> GetByMerchantAsync(Guid merchantId, ListPaymentsRequest request ,CancellationToken cancellationToken);
    }
}
