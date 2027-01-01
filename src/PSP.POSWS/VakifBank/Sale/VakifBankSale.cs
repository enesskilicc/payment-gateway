namespace PSP.POSWS.VakifBank.Sale;

public class VakifBankSale
{
    public async Task<VakifBankVposResponse> Send(string eci, string cavv, string enrollmentRequestId)
    {
        var xml = VakifBankSaleRequest.Create(10, "5521010140829928", "202912", "691",
            eci, cavv, enrollmentRequestId, "127.0.0.1");

        var response = await new VakifBankVposClient().Send(xml);
        return response;
    }
}