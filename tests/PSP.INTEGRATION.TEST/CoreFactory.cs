extern alias core;

using System.Security.Cryptography;
using System.Text;
using core::PSP.CORE.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace PSP.INTEGRATION.TEST;

public sealed class CoreFactory : WebApplicationFactory<ServiceKeyAuthenticator>
{
    public const string NoPermissionKey = "no-permission-service-key";

    public static readonly IReadOnlyDictionary<string, string> ServiceKeys = new Dictionary<string, string>
    {
        ["Api"] = "api-service-key",
        ["Posws"] = "posws-service-key"
    };

    public string ConnectionString { get; init; } =
        "Server=127.0.0.1,1;Database=none;User Id=none;Password=none;Encrypt=False;Connect Timeout=1";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
        builder.UseSetting("ServiceKeys:NoPermission", Hash(NoPermissionKey));

        foreach (var (service, key) in ServiceKeys)
            builder.UseSetting($"ServiceKeys:{service}", Hash(key));
    }

    private static string Hash(string key) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
}
