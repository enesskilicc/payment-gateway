using PSP.APPLICATION.Abstractions;
using PSP.APPLICATION.PaymentProcessor;
using PSP.DOMAIN.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace PSP.INFRASTRUCTURE.Processing
{
    public sealed class FakePaymentProcessor : IPaymentProcessor
    {
        public Task<AuthorizationResult> AuthorizeAsync(Payment payment, CancellationToken cancellationToken)
        {
            return Task.FromResult(new AuthorizationResult(true, null));
        }

        public Task<CaptureResult> CaptureAsync(Payment payment, Money amount, CancellationToken cancellationToken)
        {
            return Task.FromResult(new CaptureResult(true,null));
        }
        public Task<VoidResult> VoidAsync(Payment payment, CancellationToken cancellationToken)
        {
            return Task.FromResult(new VoidResult(true,null));
        }
        public Task<RefundResult> RefundAsync(Payment payment, Money amount, CancellationToken cancellationToken)
        {
            return Task.FromResult(new RefundResult(true, null));
        }
    }
}
