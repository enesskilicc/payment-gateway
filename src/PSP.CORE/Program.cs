using PSP.APPLICATION;
using PSP.INFRASTRUCTURE;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default") ?? throw new InvalidOperationException("ConnectionStrings:Default ayarı bulunamadı!");
// Add services to the container.
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddApplication();

var app = builder.Build();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));


app.Run();
