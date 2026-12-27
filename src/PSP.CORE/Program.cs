using PSP.APPLICATION;
using PSP.APPLICATION.Merchants;
using PSP.CONTRACTS;
using PSP.CONTRACTS.Merchants;
using PSP.INFRASTRUCTURE;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default") ?? throw new InvalidOperationException("ConnectionStrings:Default ayarı bulunamadı!");
// Add services to the container.
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddApplication();

var app = builder.Build();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));

app.MapPost("/core/" + OperationNames.GetMerchant, async (GetMerchantRequest request, GetMerchantOperation operation, CancellationToken cancellationToken) =>
{
    var response =  await operation.ExecuteAsync(request, cancellationToken);
    return response is null ? Results.NotFound() :  Results.Ok(response);
});



app.Run();
