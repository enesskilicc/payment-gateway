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
using PSP.APPLICATION.Abstractions;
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

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IApiKeyRepository>(new SingleApiKeyRepository(_apiKey));
            services.AddSingleton<IMerchantRepository>(new SingleMerchantRepository(_merchant));
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                var configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
                configuration.SigningKeys.Add(_signingKey);
                options.ConfigurationManager =
                    new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
            });
        });
    }

    private sealed class SingleApiKeyRepository(ApiKey apiKey) : IApiKeyRepository
    {
        public Task<ApiKey?> GetByHashAsync(string keyHash, CancellationToken cancellationToken) =>
            Task.FromResult(keyHash == apiKey.KeyHash ? apiKey : null);

        public Task<List<ApiKey>> ListByMerchantAsync(Guid merchantId, CancellationToken cancellationToken) =>
            Task.FromResult(merchantId == apiKey.MerchantId ? new List<ApiKey> { apiKey } : []);

        public Task AddAsync(ApiKey added, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ApiKey?> GetByIdAsync(Guid id, Guid merchantId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class SingleMerchantRepository(Merchant merchant) : IMerchantRepository
    {
        public Task<Merchant?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(id == merchant.Id ? merchant : null);

        public Task<Merchant?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct) => GetByIdAsync(id, ct);

        public Task AddAsync(Merchant added, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
