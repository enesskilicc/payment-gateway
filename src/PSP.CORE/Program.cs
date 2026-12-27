using Microsoft.EntityFrameworkCore;
using PSP.APPLICATION;
using PSP.APPLICATION.Merchants;
using PSP.CONTRACTS;
using PSP.CONTRACTS.Merchants;
using PSP.CORE;
using PSP.CORE.Authentication;
using PSP.CORE.ExceptionHandling;
using PSP.INFRASTRUCTURE;
using PSP.INFRASTRUCTURE.Persistence;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default") ?? throw new InvalidOperationException("ConnectionStrings:Default ayarı bulunamadı!");
// Add services to the container.
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddApplication();
builder.Services.AddSingleton<ServiceKeyAuthenticator>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

if (args.Contains("--migrate"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<PspDbContext>().Database.MigrateAsync();
    return;
}
app.UseExceptionHandler();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));

app.MapOperation<GetMerchantOperation, GetMerchantRequest, GetMerchantResponse>(OperationNames.GetMerchant,"Api");


app.Run();
