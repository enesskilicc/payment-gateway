using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using PSP.API.Authentication;
using PSP.API.ExceptionHandling;
using PSP.API.Idempotency;
using PSP.API.OpenApi;
using PSP.APPLICATION;
using PSP.CONTRACTS;
using PSP.INFRASTRUCTURE;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Default") ?? throw new InvalidOperationException("ConnectionStrings:Default ayarı bulunamadı!");
// Add services to the container.
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddApplication();

var coreBaseUrl = builder.Configuration["Core:BaseUrl"]
                  ?? throw new InvalidOperationException("Core:BaseUrl ayarı bulunamadı!");
var coreServiceKey = builder.Configuration["Core:ServiceKey"]
                     ?? throw new InvalidOperationException("Core:ServiceKey ayarı bulunamadı!");

builder.Services.AddHttpClient<CoreClient>(client =>
{
    client.BaseAddress = new Uri(coreBaseUrl);
    client.DefaultRequestHeaders.Add(CoreHeaders.ServiceKey, coreServiceKey);
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var factory = context.HttpContext.RequestServices
                .GetRequiredService<ProblemDetailsFactory>();

            var problemDetails = factory.CreateValidationProblemDetails(
                context.HttpContext,
                context.ModelState,
                statusCode: StatusCodes.Status400BadRequest,
                title: "Geçersiz istek!");

            problemDetails.Extensions["code"] = ApiErrorCodes.InvalidRequest;

            return new BadRequestObjectResult(problemDetails)
            {
                ContentTypes = { "application/problem+json" }
            };
        };
    });

builder.Services.AddOptions<IdempotencyOptions>().BindConfiguration("Idempotency").ValidateDataAnnotations().ValidateOnStart();

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
});
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

const string ApiKeyOrJwt = "ApiKeyOrJwt";

var keycloakAuthority = builder.Configuration["Keycloak:Authority"]
                        ?? throw new InvalidOperationException("Keycloak:Authority ayarı bulunamadı!");
var keycloakAudience = builder.Configuration["Keycloak:Audience"]
                       ?? throw new InvalidOperationException("Keycloak:Audience ayarı bulunamadı!");

builder.Services.AddAuthentication(ApiKeyOrJwt)
    .AddPolicyScheme(ApiKeyOrJwt, "API key veya Keycloak JWT", options =>
    {
        options.ForwardDefaultSelector = context =>
        {
            string? authorization = context.Request.Headers.Authorization;

            return string.IsNullOrEmpty(authorization)
                   || authorization.StartsWith("Bearer sk_", StringComparison.Ordinal)
                ? ApiKeyAuthenticationHandler.SchemeName
                : JwtBearerDefaults.AuthenticationScheme;
        };
    })
    .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationHandler.SchemeName, null)
    .AddJwtBearer(options =>
    {
        options.Authority = keycloakAuthority;
        options.Audience = keycloakAudience;
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.MapInboundClaims = false;
        options.TokenValidationParameters.RoleClaimType = Roles.ClaimType;
        options.TokenValidationParameters.ClockSkew = TimeSpan.FromSeconds(30);
    });

builder.Services.AddPspAuthorization();


var app = builder.Build();
app.UseExceptionHandler();
app.MapOpenApi().AllowAnonymous();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "PSP API v1");
});
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
