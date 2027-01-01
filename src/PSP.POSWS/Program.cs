using System.Text;
using PSP.CONTRACTS;
using PSP.POSWS.GarantiBBVA;
using PSP.POSWS.VakifBank.Cancel;
using PSP.POSWS.VakifBank.Refund;
using PSP.POSWS.VakifBank.Sale;
using PSP.POSWS.VakifBank.ThreeD;

var builder = WebApplication.CreateBuilder(args);

var coreBaseUrl = builder.Configuration["Core:BaseUrl"]
                  ?? throw new InvalidOperationException("Core:BaseUrl ayarı bulunamadı!");
var coreServiceKey = builder.Configuration["Core:ServiceKey"]
                     ?? throw new InvalidOperationException("Core:ServiceKey ayarı bulunamadı!");

builder.Services.AddHttpClient<CoreClient>(client =>
{
    client.BaseAddress = new Uri(coreBaseUrl);
    client.DefaultRequestHeaders.Add(CoreHeaders.ServiceKey, coreServiceKey);
});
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

app.MapGet("/vakifbank", async () =>
{
    var enrollment = await new VakifBankEnrollment().Send();

    if (enrollment.Status != "Y")
    {
        return Results.Json(enrollment);
    }

    var html = VakifBankAcsForm.Create(enrollment);

    return Results.Content(html, "text/html");
});

app.MapPost("/vakifbank/success", async (HttpRequest request) =>
{
    var form = await request.ReadFormAsync();

    if (form["Status"].ToString() != "Y" || form["MdStatus"].ToString() != "1")
    {
        return Results.Json(form.ToDictionary(x => x.Key, x => x.Value.ToString()));
    }

    var result = await new VakifBankSale().Send(form["Eci"].ToString(), form["Cavv"].ToString(),
        form["VerifyEnrollmentRequestId"].ToString());
    return Results.Json(result);
});

app.MapPost("/vakifbank/failure", async (HttpRequest request) =>
{
    var form = await request.ReadFormAsync();
    return Results.Json(form.ToDictionary(x => x.Key, x => x.Value.ToString()));
});

app.MapGet("/vakifbank/cancel/{transactionId}", async (string transactionId) =>
{
    var cancelResponse = await new VakifBankCancel().Send(transactionId,"127.0.0.1");

    return Results.Json(cancelResponse);
});

app.MapGet("/vakifbank/refund/{transactionId}/{amount}", async (string transactionId,decimal amount) =>
{
    var refundResponse = await new VakifBankRefund().Send(transactionId,amount,949,"127.0.0.1");

    return Results.Json(refundResponse);
});



app.Run();