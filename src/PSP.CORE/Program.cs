using Microsoft.EntityFrameworkCore;
using PSP.APPLICATION;
using PSP.APPLICATION.ApiKeys;
using PSP.APPLICATION.Idempotency;
using PSP.APPLICATION.Merchants;
using PSP.APPLICATION.Payments;
using PSP.CONTRACTS;
using PSP.CONTRACTS.ApiKeys;
using PSP.CONTRACTS.Idempotency;
using PSP.CONTRACTS.Merchants;
using PSP.CONTRACTS.Payments;
using PSP.CORE;
using PSP.CORE.Authentication;
using PSP.CORE.ExceptionHandling;
using PSP.INFRASTRUCTURE;
using PSP.INFRASTRUCTURE.Persistence;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default") ?? throw new InvalidOperationException("ConnectionStrings:Default ayarı bulunamadı!");
// Add services to the container.
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddApplication();
builder.Services.AddSingleton<ServiceKeyAuthenticator>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

if (args.Contains("--migrate"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<PspDbContext>().Database.MigrateAsync();
    return;
}
app.UseExceptionHandler();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));

app.MapOperation<CreateMerchantOperation, CreateMerchantRequest, CreateMerchantResponse>(OperationNames.CreateMerchant, "Api");
app.MapOperation<GetMerchantOperation, GetMerchantRequest, GetMerchantResponse>(OperationNames.GetMerchant, "Api");
app.MapOperation<GetMerchantDetailsOperation, GetMerchantDetailsRequest, MerchantDetailsResponse>(OperationNames.GetMerchantDetails, "Api");
app.MapOperation<UpdateMerchantDetailsOperation, UpdateMerchantDetailsRequest, MerchantDetailsResponse>(OperationNames.UpdateMerchantDetails, "Api");

app.MapOperation<CreateApiKeyOperation, CreateApiKeyRequest, CreateApiKeyResponse>(OperationNames.CreateApiKey, "Api");
app.MapOperation<ListApiKeysOperation, ListApiKeysRequest, ListApiKeysResponse>(OperationNames.ListApiKeys, "Api");
app.MapOperation<RevokeApiKeyOperation, RevokeApiKeyRequest, RevokeApiKeyResponse>(OperationNames.RevokeApiKey, "Api");
app.MapOperation<AuthenticateApiKeyOperation, AuthenticateApiKeyRequest, AuthenticateApiKeyResponse>(OperationNames.AuthenticateApiKey, "Api");

app.MapOperation<CreatePaymentOperation, CreatePaymentRequest, PaymentResponse>(OperationNames.CreatePayment, "Api");
app.MapOperation<GetPaymentOperation, GetPaymentRequest, PaymentResponse>(OperationNames.GetPayment, "Api");
app.MapOperation<ListPaymentsOperation, ListPaymentsRequest, PagedResponse<PaymentResponse>>(OperationNames.ListPayments, "Api");
app.MapOperation<ConfirmPaymentOperation, ConfirmPaymentRequest, PaymentResponse>(OperationNames.ConfirmPayment, "Api");
app.MapOperation<CapturePaymentOperation, CapturePaymentRequest, PaymentResponse>(OperationNames.CapturePayment, "Api");
app.MapOperation<VoidPaymentOperation, VoidPaymentRequest, PaymentResponse>(OperationNames.VoidPayment, "Api");
app.MapOperation<RefundPaymentOperation, RefundPaymentRequest, PaymentResponse>(OperationNames.RefundPayment, "Api");
app.MapOperation<BeginSaleOperation, BeginSaleRequest, BeginSaleResponse>(OperationNames.BeginSale, "Posws");
app.MapOperation<CompleteSaleOperation, CompleteSaleRequest, PaymentResponse>(OperationNames.CompleteSale, "Posws");

app.MapOperation<BeginIdempotentRequestOperation, BeginIdempotentRequestRequest, BeginIdempotentRequestResponse>(OperationNames.BeginIdempotentRequest, "Api");
app.MapOperation<CompleteIdempotentRequestOperation, CompleteIdempotentRequestRequest, CompleteIdempotentRequestResponse>(OperationNames.CompleteIdempotentRequest, "Api");
app.MapOperation<ReleaseIdempotentRequestOperation, ReleaseIdempotentRequestRequest, ReleaseIdempotentRequestResponse>(OperationNames.ReleaseIdempotentRequest, "Api");


app.Run();
