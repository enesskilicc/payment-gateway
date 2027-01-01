namespace PSP.CONTRACTS;

public static class OperationNames
{
    public const string CreateMerchant = "CreateMerchant";
    public const string GetMerchant = "GetMerchant";
    public const string GetMerchantDetails = "GetMerchantDetails";
    public const string UpdateMerchantDetails = "UpdateMerchantDetails";

    public const string CreateApiKey = "CreateApiKey";
    public const string ListApiKeys = "ListApiKeys";
    public const string RevokeApiKey = "RevokeApiKey";
    public const string AuthenticateApiKey = "AuthenticateApiKey";

    public const string CreatePayment = "CreatePayment";
    public const string BeginSale = "BeginSale";
    public const string CompleteSale = "CompleteSale";
    public const string GetPayment = "GetPayment";
    public const string ListPayments = "ListPayments";
    public const string ConfirmPayment = "ConfirmPayment";
    public const string CapturePayment = "CapturePayment";
    public const string VoidPayment = "VoidPayment";
    public const string RefundPayment = "RefundPayment";

    public const string BeginIdempotentRequest = "BeginIdempotentRequest";
    public const string CompleteIdempotentRequest = "CompleteIdempotentRequest";
    public const string ReleaseIdempotentRequest = "ReleaseIdempotentRequest";
}
