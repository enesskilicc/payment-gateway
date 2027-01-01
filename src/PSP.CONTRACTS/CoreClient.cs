using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PSP.CONTRACTS.ApiKeys;
using PSP.CONTRACTS.Idempotency;
using PSP.CONTRACTS.Merchants;
using PSP.CONTRACTS.Payments;

namespace PSP.CONTRACTS;

public sealed class CoreClient(HttpClient httpClient)
{
    public Task<CreateMerchantResponse> CreateMerchantAsync(CreateMerchantRequest request,
        CancellationToken cancellationToken) =>
        SendRequiredAsync<CreateMerchantRequest, CreateMerchantResponse>(
            OperationNames.CreateMerchant, request, null, cancellationToken);

    public Task<GetMerchantResponse?> GetMerchantAsync(Guid merchantId, CancellationToken cancellationToken) =>
        SendAsync<GetMerchantRequest, GetMerchantResponse>(
            OperationNames.GetMerchant, new GetMerchantRequest(merchantId), null, cancellationToken);

    public Task<MerchantDetailsResponse?>
        GetMerchantDetailsAsync(Guid merchantId, CancellationToken cancellationToken) =>
        SendAsync<GetMerchantDetailsRequest, MerchantDetailsResponse>(
            OperationNames.GetMerchantDetails, new GetMerchantDetailsRequest(), merchantId, cancellationToken);

    public Task<MerchantDetailsResponse?> UpdateMerchantDetailsAsync(Guid merchantId,
        UpdateMerchantDetailsRequest request,
        CancellationToken cancellationToken) =>
        SendAsync<UpdateMerchantDetailsRequest, MerchantDetailsResponse>(
            OperationNames.UpdateMerchantDetails, request, merchantId, cancellationToken);

    public Task<CreateApiKeyResponse?> CreateApiKeyAsync(Guid merchantId, CancellationToken cancellationToken) =>
        SendAsync<CreateApiKeyRequest, CreateApiKeyResponse>(
            OperationNames.CreateApiKey, new CreateApiKeyRequest(), merchantId, cancellationToken);

    public Task<ListApiKeysResponse> ListApiKeysAsync(Guid merchantId, CancellationToken cancellationToken) =>
        SendRequiredAsync<ListApiKeysRequest, ListApiKeysResponse>(
            OperationNames.ListApiKeys, new ListApiKeysRequest(), merchantId, cancellationToken);

    public Task<RevokeApiKeyResponse?> RevokeApiKeyAsync(Guid merchantId, Guid keyId,
        CancellationToken cancellationToken) =>
        SendAsync<RevokeApiKeyRequest, RevokeApiKeyResponse>(
            OperationNames.RevokeApiKey, new RevokeApiKeyRequest(keyId), merchantId, cancellationToken);

    public Task<AuthenticateApiKeyResponse?> AuthenticateApiKeyAsync(string keyHash,
        CancellationToken cancellationToken) =>
        SendAsync<AuthenticateApiKeyRequest, AuthenticateApiKeyResponse>(
            OperationNames.AuthenticateApiKey, new AuthenticateApiKeyRequest(keyHash), null, cancellationToken);

    public Task<PaymentResponse> CreatePaymentAsync(Guid merchantId, CreatePaymentRequest request,
        CancellationToken cancellationToken) =>
        SendRequiredAsync<CreatePaymentRequest, PaymentResponse>(
            OperationNames.CreatePayment, request, merchantId, cancellationToken);

    public Task<PaymentResponse?>
        GetPaymentAsync(Guid merchantId, Guid paymentId, CancellationToken cancellationToken) =>
        SendAsync<GetPaymentRequest, PaymentResponse>(
            OperationNames.GetPayment, new GetPaymentRequest(paymentId), merchantId, cancellationToken);

    public Task<PagedResponse<PaymentResponse>> ListPaymentsAsync(Guid merchantId, ListPaymentsRequest request,
        CancellationToken cancellationToken) =>
        SendRequiredAsync<ListPaymentsRequest, PagedResponse<PaymentResponse>>(
            OperationNames.ListPayments, request, merchantId, cancellationToken);

    public Task<PaymentResponse?> ConfirmPaymentAsync(Guid merchantId, Guid paymentId,
        CancellationToken cancellationToken) =>
        SendAsync<ConfirmPaymentRequest, PaymentResponse>(
            OperationNames.ConfirmPayment, new ConfirmPaymentRequest(paymentId), merchantId, cancellationToken);

    public Task<PaymentResponse?> CapturePaymentAsync(Guid merchantId, Guid paymentId, long? amount,
        CancellationToken cancellationToken) =>
        SendAsync<CapturePaymentRequest, PaymentResponse>(
            OperationNames.CapturePayment, new CapturePaymentRequest(paymentId, amount), merchantId, cancellationToken);

    public Task<PaymentResponse?>
        VoidPaymentAsync(Guid merchantId, Guid paymentId, CancellationToken cancellationToken) =>
        SendAsync<VoidPaymentRequest, PaymentResponse>(
            OperationNames.VoidPayment, new VoidPaymentRequest(paymentId), merchantId, cancellationToken);

    public Task<PaymentResponse?> RefundPaymentAsync(Guid merchantId, Guid paymentId, long? amount,
        CancellationToken cancellationToken) =>
        SendAsync<RefundPaymentRequest, PaymentResponse>(
            OperationNames.RefundPayment, new RefundPaymentRequest(paymentId, amount), merchantId, cancellationToken);

    public Task<BeginIdempotentRequestResponse> BeginIdempotentRequestAsync(Guid merchantId,
        BeginIdempotentRequestRequest request, CancellationToken cancellationToken) =>
        SendRequiredAsync<BeginIdempotentRequestRequest, BeginIdempotentRequestResponse>(
            OperationNames.BeginIdempotentRequest, request, merchantId, cancellationToken);

    public Task CompleteIdempotentRequestAsync(Guid merchantId, CompleteIdempotentRequestRequest request,
        CancellationToken cancellationToken) =>
        SendRequiredAsync<CompleteIdempotentRequestRequest, CompleteIdempotentRequestResponse>(
            OperationNames.CompleteIdempotentRequest, request, merchantId, cancellationToken);

    public Task ReleaseIdempotentRequestAsync(Guid merchantId, Guid recordId, CancellationToken cancellationToken) =>
        SendRequiredAsync<ReleaseIdempotentRequestRequest, ReleaseIdempotentRequestResponse>(
            OperationNames.ReleaseIdempotentRequest, new ReleaseIdempotentRequestRequest(recordId), merchantId,
            cancellationToken);

    private async Task<TResponse> SendRequiredAsync<TRequest, TResponse>(string operationName, TRequest request,
        Guid? merchantId, CancellationToken cancellationToken) where TResponse : class =>
        await SendAsync<TRequest, TResponse>(operationName, request, merchantId, cancellationToken)
        ?? throw new InvalidOperationException($"Core {operationName} işlemine boş yanıt döndü!");


    public Task<BeginSaleResponse?>
        BeginSaleAsync(Guid merchantId, Guid paymentId, CancellationToken cancellationToken) =>
        SendAsync<BeginSaleRequest, BeginSaleResponse>(
            OperationNames.BeginSale, new BeginSaleRequest(paymentId), merchantId, cancellationToken);


    public Task<PaymentResponse?> CompleteSaleAsync(Guid merchantId, CompleteSaleRequest request,
        CancellationToken cancellationToken) =>
        SendAsync<CompleteSaleRequest, PaymentResponse>(
            OperationNames.CompleteSale, request, merchantId, cancellationToken);


    private async Task<TResponse?> SendAsync<TRequest, TResponse>(string operationName, TRequest request,
        Guid? merchantId, CancellationToken cancellationToken) where TResponse : class
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, $"core/{operationName}");
        message.Content = JsonContent.Create(request);
        if (merchantId is not null)
            message.Headers.Add(CoreHeaders.MerchantId, merchantId.Value.ToString());

        using var response = await httpClient.SendAsync(message, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        if (!response.IsSuccessStatusCode)
            throw await CreateExceptionAsync(response, cancellationToken);

        return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken);
    }

    private static async Task<CoreException> CreateExceptionAsync(HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var statusCode = (int)response.StatusCode;
        if (response.Content.Headers.ContentType?.MediaType != "application/problem+json")
            return new CoreException(statusCode, null, null, null);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        return new CoreException(statusCode, Read("code"), Read("title"), Read("detail"));

        string? Read(string name) => problem.TryGetProperty(name, out var value) ? value.GetString() : null;
    }
}