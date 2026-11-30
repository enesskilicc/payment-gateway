using PSP.APPLICATION.PaymentProcessor;
using PSP.DOMAIN.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace PSP.APPLICATION.Abstractions
{
    public interface IPaymentProcessor
    {
        Task<AuthorizationResult> AuthorizeAsync(Payment payment,CancellationToken cancellationToken );
        Task<CaptureResult> CaptureAsync(Payment payment,Money amount,CancellationToken cancellationToken);
        Task<VoidResult> VoidAsync(Payment payment,CancellationToken cancellationToken);
        Task<RefundResult> RefundAsync(Payment payment,Money amount,CancellationToken cancellationToken);
    }
}
