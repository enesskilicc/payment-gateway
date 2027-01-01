namespace PSP.POSWS.VakifBank.Cancel;

public class VakifBankCancel
{
    public async Task<VakifBankVposResponse> Send(string transactionId, string clientIp)
    {
        var xml = VakifBankCancelRequest.Create(transactionId, clientIp);

        var response = await new VakifBankVposClient().Send(xml);
        return response;
    }
}