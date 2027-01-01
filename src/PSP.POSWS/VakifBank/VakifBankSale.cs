namespace PSP.POSWS.VakifBank;

public class VakifBankSale
{
    public async Task<VakifBankSaleResponse> Send(string eci, string cavv, string enrollmentRequestId)
    {
        var xml = VakifBankSaleRequest.Create(10, "5521010140829928", "202912", "691",
            eci, cavv, enrollmentRequestId, "127.0.0.1");

        var formData = new FormUrlEncodedContent(new Dictionary<string, string> { { "prmstr", xml } });

        var client = new HttpClient();

        var response = await client.PostAsync(VakifBankSettings.SaleAddress, formData);

        return VakifBankSaleResponse.Parse(await response.Content.ReadAsStringAsync());
    }
}