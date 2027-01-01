using Microsoft.Extensions.DependencyInjection;
using PSP.APPLICATION.Abstractions;
using PSP.APPLICATION.ApiKeys;
using PSP.APPLICATION.Idempotency;
using PSP.APPLICATION.Merchants;
using PSP.APPLICATION.Payments;

namespace PSP.APPLICATION
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddScoped<CurrentMerchant>();
            services.AddScoped<PaymentService>();

            services.AddScoped<CreateMerchantOperation>();
            services.AddScoped<GetMerchantOperation>();
            services.AddScoped<GetMerchantDetailsOperation>();
            services.AddScoped<UpdateMerchantDetailsOperation>();

            services.AddScoped<CreateApiKeyOperation>();
            services.AddScoped<ListApiKeysOperation>();
            services.AddScoped<RevokeApiKeyOperation>();
            services.AddScoped<AuthenticateApiKeyOperation>();

            services.AddScoped<CreatePaymentOperation>();
            services.AddScoped<GetPaymentOperation>();
            services.AddScoped<ListPaymentsOperation>();
            services.AddScoped<ConfirmPaymentOperation>();
            services.AddScoped<CapturePaymentOperation>();
            services.AddScoped<VoidPaymentOperation>();
            services.AddScoped<RefundPaymentOperation>();
            services.AddScoped<BeginSaleOperation>();
            services.AddScoped<CompleteSaleOperation>();

            services.AddScoped<BeginIdempotentRequestOperation>();
            services.AddScoped<CompleteIdempotentRequestOperation>();
            services.AddScoped<ReleaseIdempotentRequestOperation>();

            return services;
        }
    }
}
