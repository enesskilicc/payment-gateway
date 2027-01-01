using PSP.DOMAIN.Enums;
using PSP.DOMAIN.Models;

namespace PSP.APPLICATION.Abstractions
{
    public interface IPaymentRepository
    {
        Task AddAsync(Payment payment, CancellationToken cancellationToken);
        Task<Payment?> GetByIdAsync(Guid id, Guid merchantId, CancellationToken cancellationToken);
        Task<(List<Payment> Items, int TotalCount)> GetByMerchantAsync(Guid merchantId, PaymentStatus? status,
            string? merchantOrderId, int page, int pageSize, CancellationToken cancellationToken);
        Task<Payment?> GetWithAttemptsAsync(Guid id, Guid merchantId, CancellationToken cancellationToken);
        Task AddTransactionAsync(Transaction transaction, CancellationToken cancellationToken);
        Task<Transaction?> GetTransactionAsync(Guid id, CancellationToken cancellationToken);
        Task<Payment?> GetByAttemptIdAsync(Guid attemptId, Guid merchantId, CancellationToken cancellationToken);
    }
}
