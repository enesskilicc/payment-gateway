namespace PSP.POSWS.VakifBank.Refund;

public class VakifBankRefund
{
    public async Task<VakifBankVposResponse> Send(string transactionId, decimal amount, int currencyCode,
        string clientIp)
    {
        var xml = VakifBankRefundRequest.Create(transactionId, amount, currencyCode, clientIp);

        var response = await new VakifBankVposClient().Send(xml);
        return response;
    }
}