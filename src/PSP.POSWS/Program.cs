using System.Text;
using PSP.POSWS.GarantiBBVA;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", async () =>
{
    string xml = GarantiBBVASaleRequest.CreateSaleRequestXml(
        Guid.NewGuid().ToString("N"), "374427543211042", "0427", "454", 100);
    using var client = new HttpClient();
    var response = await client.PostAsync(GarantiBBVASettings.Address,
        new StringContent(xml, Encoding.UTF8, "application/xml"));
    return await response.Content.ReadAsStringAsync();
});


app.Run();