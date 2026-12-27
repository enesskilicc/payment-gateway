using PSP.APPLICATION.Abstractions;
using PSP.DOMAIN.Models;
using System;
using System.Collections.Generic;
using System.Text;
using PSP.CONTRACTS;
using PSP.CONTRACTS.Payments;
using AddressType = PSP.DOMAIN.Enums.AddressType;
using CaptureMethod = PSP.DOMAIN.Enums.CaptureMethod;
using ItemType = PSP.DOMAIN.Enums.ItemType;
using PaymentChannel = PSP.DOMAIN.Enums.PaymentChannel;
using PaymentMethod = PSP.DOMAIN.Enums.PaymentMethod;
using PaymentStatus = PSP.DOMAIN.Enums.PaymentStatus;

namespace PSP.APPLICATION.Payments
{
    public sealed class PaymentService
    {
        private readonly IPaymentRepository _paymentRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMerchantRepository _merchantRepository;
        private readonly IPaymentProcessor _paymentProcessor;
        private readonly TimeProvider _timeProvider;

        public PaymentService(IPaymentRepository paymentRepository, IUnitOfWork unitOfWork,
            IMerchantRepository merchantRepository, IPaymentProcessor paymentProcessor,
            TimeProvider timeProvider)
        {
            _paymentRepository = paymentRepository;
            _unitOfWork = unitOfWork;
            _merchantRepository = merchantRepository;
            _paymentProcessor = paymentProcessor;
            _timeProvider = timeProvider;
        }

        public async Task<PaymentResponse> CreateAsync(Guid merchantId, CreatePaymentRequest request,
            CancellationToken cancellationToken)
        {
            var merchant = await _merchantRepository.GetByIdAsync(merchantId, cancellationToken) ??
                           throw new InvalidOperationException($"Doğrulanmış merchant bulunamadı: {merchantId}");
            merchant.EnsureActive();
            var now = _timeProvider.GetUtcNow();
            var money = new Money(request.Amount, request.Currency);
            var payment = new Payment(merchant.Id, money, request.MerchantOrderId, CaptureMethod.Manual,
                PaymentChannel.Web, now, request.Description);
            
            foreach (var item in request.BasketItems)
            {
                payment.AddItem(new PaymentItem(
                    payment.Id,
                    item.ItemId,
                    item.Name,
                    null,
                    null,
                    item.ItemType!.Value.ToDomain<ItemType>(),
                    item.Quantity,
                    new Money(item.UnitPrice, request.Currency),
                    new Money(0, request.Currency),
                    new Money(0, request.Currency)));
            }
            
            payment.AddAddress(CreateAddress(payment.Id, AddressType.Billing, request.BillingAddress));

            if (request.ShippingAddress is not null)
            {
                payment.AddAddress(CreateAddress(payment.Id, AddressType.Shipping, request.ShippingAddress));
            }
            

            payment.SetCustomer(new PaymentCustomer(
                payment.Id,
                request.Customer.FirstName,
                request.Customer.LastName,
                request.Customer.Email,
                request.Customer.PhoneNumber,
                request.Customer.IpAddress,
                now
                ));

            var attempt = payment.StartPaymentAttempt(request.PaymentMethod.Type!.Value.ToDomain<PaymentMethod>(), now);
            
            attempt.SetPaymentCardDetail(new PaymentCardDetail(
                attempt.Id,
                request.PaymentMethod.Card.CardNumber,
                now
                ));

            await _paymentRepository.AddAsync(payment, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return payment.ToResponse();
        }


        public async Task<PaymentResponse?> GetByIdAsync(Guid id, Guid merchantId, CancellationToken cancellationToken)
        {
            var payment = await _paymentRepository.GetByIdAsync(id, merchantId, cancellationToken);

            if (payment is null)
                return null;

            return payment.ToResponse();
        }

        public async Task<PaymentResponse?> ConfirmAsync(Guid id, Guid merchantId, CancellationToken cancellationToken)
        {
            var merchant = await _merchantRepository.GetByIdAsync(merchantId, cancellationToken) ??
                           throw new InvalidOperationException($"Doğrulanmış merchant bulunamadı: {merchantId}");


            merchant.EnsureActive();

            var payment = await _paymentRepository.GetByIdAsync(id, merchantId, cancellationToken);

            if (payment is null)
                return null;

            payment.EnsureConfirmable(_timeProvider.GetUtcNow());

            var authorizeResult = await _paymentProcessor.AuthorizeAsync(payment, cancellationToken);

            if (authorizeResult.Approved)
                payment.Authorize();

            else
                payment.Fail();

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return payment.ToResponse();
        }


        public async Task<PaymentResponse?> CaptureAsync(Guid id, Guid merchantId, long? amount,
            CancellationToken cancellationToken)
        {
            var merchant = await _merchantRepository.GetByIdAsync(merchantId, cancellationToken) ??
                           throw new InvalidOperationException($"Doğrulanmış merchant bulunamadı: {merchantId}");

            merchant.EnsureActive();

            var payment = await _paymentRepository.GetByIdAsync(id, merchantId, cancellationToken);
            if (payment is null)
                return null;

            Money captureAmount;
            if (amount is null)
                captureAmount = payment.Amount;

            else
                captureAmount = new Money(amount.Value, payment.Amount.Currency);


            payment.EnsureCapturable(captureAmount);

            var captureResult = await _paymentProcessor.CaptureAsync(payment, captureAmount, cancellationToken);

            if (captureResult.Approved)
                payment.Capture(captureAmount);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return payment.ToResponse();
        }

        public async Task<PaymentResponse?> VoidAsync(Guid id, Guid merchantId, CancellationToken cancellationToken)
        {
            var merchant = await _merchantRepository.GetByIdAsync(merchantId, cancellationToken) ??
                           throw new InvalidOperationException($"Doğrulanmış merchant bulunamadı: {merchantId}");

            var payment = await _paymentRepository.GetByIdAsync(id, merchantId, cancellationToken);
            if (payment is null)
                return null;

            payment.EnsureVoidable();

            var voidResult = await _paymentProcessor.VoidAsync(payment, cancellationToken);

            if (voidResult.Approved)
                payment.Void();

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return payment.ToResponse();
        }


        public async Task<PaymentResponse?> RefundAsync(Guid id, Guid merchantId, long? amount,
            CancellationToken cancellationToken)
        {
            var merchant = await _merchantRepository.GetByIdAsync(merchantId, cancellationToken) ??
                           throw new InvalidOperationException($"Doğrulanmış merchant bulunamadı: {merchantId}");

            Money refundAmount;
            var payment = await _paymentRepository.GetByIdAsync(id, merchantId, cancellationToken);
            if (payment is null)
                return null;

            if (amount is null)
                refundAmount = payment.RemainingRefundable;
            else
                refundAmount = new Money(amount.Value, payment.Amount.Currency);

            payment.EnsureRefundable(refundAmount);

            var refundResult = await _paymentProcessor.RefundAsync(payment, refundAmount, cancellationToken);

            if (refundResult.Approved)
                payment.Refund(refundAmount);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return payment.ToResponse();
        }

        public async Task<PagedResponse<PaymentResponse>> ListAsync(Guid merchantId, ListPaymentsRequest request,
            CancellationToken cancellationToken)
        {
            var (payments, totalCount) =
                await _paymentRepository.GetByMerchantAsync(merchantId, request.Status?.ToDomain<PaymentStatus>(),
                    request.MerchantOrderId, request.Page, request.PageSize, cancellationToken);

            var items = payments.Select(x => x.ToResponse()).ToList();

            return new PagedResponse<PaymentResponse>(items, TotalCount: totalCount, Page: request.Page,
                PageSize: request.PageSize);
        }
        
        private static PaymentAddress CreateAddress(Guid paymentId, AddressType addressType, PaymentAddressRequest address)
        {
            return new PaymentAddress(
                paymentId,
                addressType,
                address.ContactName,
                address.PhoneNumber,
                address.AddressLine1,
                address.AddressLine2,
                address.District,
                address.City,
                address.State,
                address.CountryCode,
                address.PostalCode);
        }

    }
}