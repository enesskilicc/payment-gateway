namespace PSP.POSWS.VakifBank;

public class VakifBankVposClient
{
    private static readonly HttpClient Client = new();

    public async Task<VakifBankVposResponse> Send(string xml)
    {
        var formData = new FormUrlEncodedContent(new Dictionary<string, string> { { "prmstr", xml } });

        var response = await Client.PostAsync(VakifBankSettings.VposAddress, formData);

        return VakifBankVposResponse.Parse(await response.Content.ReadAsStringAsync());
    }
}