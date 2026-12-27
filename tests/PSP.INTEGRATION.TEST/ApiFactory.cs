using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using PSP.CONTRACTS;
using PSP.CONTRACTS.ApiKeys;
using PSP.DOMAIN.Models;

namespace PSP.INTEGRATION.TEST;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private const string Issuer = "http://keycloak.test/realms/enespay";
    private const string Audience = "enespay-api";

    private readonly SymmetricSecurityKey _signingKey = new(RandomNumberGenerator.GetBytes(32));
    private readonly Merchant _merchant = new("Test İşyeri", DateTimeOffset.UnixEpoch);
    private readonly ApiKey _apiKey;

    public ApiFactory()
    {
        (_apiKey, PlainApiKey) = ApiKey.Generate(_merchant.Id, DateTimeOffset.UnixEpoch);
    }

    public string PlainApiKey { get; }

    public string CreateToken(bool withMerchant, params string[] roles)
    {
        var claims = roles.Select(role => new Claim("roles", role)).ToList();
        if (withMerchant)
            claims.Add(new Claim("merchant_id", _merchant.Id.ToString()));

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256)
        });
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default",
            "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=1");
        builder.UseSetting("Keycloak:Authority", Issuer);
        builder.UseSetting("Keycloak:Audience", Audience);
        builder.UseSetting("Idempotency:HashKey", "integration-test-key");
        builder.UseSetting("Core:BaseUrl", "https://core.test");
        builder.UseSetting("Core:ServiceKey", "integration-test-service-key");

        builder.ConfigureTestServices(services =>
        {
            services.AddHttpClient<CoreClient>()
                .ConfigurePrimaryHttpMessageHandler(() => new FakeCore(_apiKey));
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                var configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
                configuration.SigningKeys.Add(_signingKey);
                options.ConfigurationManager =
                    new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
            });
        });
    }

    private sealed class FakeCore(ApiKey apiKey) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken) => request.RequestUri!.Segments[^1] switch
        {
            OperationNames.AuthenticateApiKey => await AuthenticateAsync(request, cancellationToken),
            OperationNames.ListApiKeys => Json(new ListApiKeysResponse([])),
            OperationNames.GetMerchant => new HttpResponseMessage(HttpStatusCode.NotFound),
            var operation => throw new NotSupportedException(operation)
        };

        private async Task<HttpResponseMessage> AuthenticateAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = await request.Content!.ReadFromJsonAsync<AuthenticateApiKeyRequest>(cancellationToken);
            return body!.KeyHash == apiKey.KeyHash
                ? Json(new AuthenticateApiKeyResponse(apiKey.MerchantId))
                : new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        private static HttpResponseMessage Json<T>(T value) =>
            new(HttpStatusCode.OK) { Content = JsonContent.Create(value) };
    }
}
