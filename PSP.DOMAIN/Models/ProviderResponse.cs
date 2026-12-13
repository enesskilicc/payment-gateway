namespace PSP.DOMAIN.Models;

public sealed record ProviderResponse
{
    public string? ProviderReference { get; }
    public string? ProviderTransactionId { get; }
    public string? AuthCode { get; }
    public string? Rrn { get; }
    public string? Stan { get; }
    public string? ResponseCode { get; }
    public string? ResponseMessage { get; }


    public ProviderResponse(string? providerReference,string? providerTransactionId, string? authCode, string? rrn, string? stan, string? responseCode, string? responseMessage)
    {
        ProviderReference = providerReference;
        ProviderTransactionId = providerTransactionId;
        AuthCode = authCode;
        Rrn = rrn;
        Stan = stan;
        ResponseCode = responseCode;
        ResponseMessage = responseMessage;
        
    }
}