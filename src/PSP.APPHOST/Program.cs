using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

var keycloakAdminPassword = AddGeneratedSecret("keycloak-admin-password");
var webClientSecret = AddGeneratedSecret("enespay-web-client-secret");
var devUserPassword = AddGeneratedSecret("dev-user-password");
var apiServiceKey = AddGeneratedSecret("psp-api-service-key");
var poswsServiceKey = AddGeneratedSecret("psp-posws-service-key");

var keycloak = builder.AddContainer("keycloak", "quay.io/keycloak/keycloak", "26.8.2")
    .WithArgs("start-dev", "--import-realm")
    .WithHttpEndpoint(port: builder.Configuration.GetValue("Keycloak:Port", 8180), targetPort: 8080, name: "http")
    .WithBindMount("../../infra/keycloak/themes", "/opt/keycloak/themes", isReadOnly: true)
    .WithBindMount("../../infra/keycloak/realms", "/opt/keycloak/data/import", isReadOnly: true)
    .WithEnvironment("KC_BOOTSTRAP_ADMIN_USERNAME", "admin")
    .WithEnvironment("KC_BOOTSTRAP_ADMIN_PASSWORD", keycloakAdminPassword)
    .WithEnvironment("ENESPAY_WEB_CLIENT_SECRET", webClientSecret)
    .WithEnvironment("ENESPAY_DEV_USER_PASSWORD", devUserPassword)
    .WithHttpHealthCheck("/realms/enespay");

var authority = ReferenceExpression.Create($"{keycloak.GetEndpoint("http")}/realms/enespay");

var pspDatabase = builder.AddSqlServer("sqlserver")
    .WithDataVolume("enespay-sqlserver-data")
    .WithHostPort(14330)
    .AddDatabase("dbPaymentGateway")
    .WithCreationScript("""
        IF DB_ID(N'dbPaymentGateway') IS NULL
            CREATE DATABASE [dbPaymentGateway] COLLATE Latin1_General_100_CI_AS_SC;
        GO
        IF EXISTS (SELECT 1 FROM sys.databases WHERE name = N'dbPaymentGateway' AND is_read_committed_snapshot_on = 0)
            ALTER DATABASE [dbPaymentGateway] SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE;
        GO
        """);

var migration = builder.AddDotnetProject("psp-migrate", "../PSP.CORE/PSP.CORE.csproj", options => options.ExcludeLaunchProfile = true)
    .WithArgs("--migrate")
    .WithReference(pspDatabase, connectionName: "Default")
    .WaitFor(pspDatabase);

var core = builder.AddDotnetProject("psp-core", "../PSP.CORE/PSP.CORE.csproj", options => options.LaunchProfileName = "https")
    .WithReference(pspDatabase, connectionName: "Default")
    .WithEnvironment(async context => context.EnvironmentVariables["ServiceKeys__Api"] = await HashAsync(apiServiceKey, context.CancellationToken))
    .WithEnvironment(async context => context.EnvironmentVariables["ServiceKeys__Posws"] = await HashAsync(poswsServiceKey, context.CancellationToken))
    .WithHttpHealthCheck("/health")
    .WaitForCompletion(migration);

builder.AddDotnetProject("psp-posws", "../PSP.POSWS/PSP.POSWS.csproj", options => options.LaunchProfileName = "http")
    .WithEnvironment("Core__BaseUrl", core.GetEndpoint("https"))
    .WithEnvironment("Core__ServiceKey", poswsServiceKey)
    .WaitFor(core);


var api = builder.AddDotnetProject("psp-api", "../PSP.API/PSP.API.csproj", options => options.LaunchProfileName = "https")
    .WithEnvironment("Keycloak__Authority", authority)
    .WithEnvironment("Core__BaseUrl", core.GetEndpoint("https"))
    .WithEnvironment("Core__ServiceKey", apiServiceKey)
    .WithHttpHealthCheck("/api/health")
    .WaitFor(keycloak)
    .WaitFor(core);

builder.AddDotnetProject("psp-web", "../PSP.WEB/PSP.WEB.csproj", options => options.LaunchProfileName = "https")
    .WithEnvironment("Keycloak__Authority", authority)
    .WithEnvironment("Keycloak__ClientSecret", webClientSecret)
    .WithEnvironment("PspApi__BaseUrl", ReferenceExpression.Create($"{api.GetEndpoint("https")}/api/"))
    .WaitFor(api);

builder.Build().Run();

IResourceBuilder<ParameterResource> AddGeneratedSecret(string name) =>
    builder.AddParameter(name, new GenerateParameterDefault { MinLength = 24, Special = false }, secret: true, persist: true);

async Task<string> HashAsync(IResourceBuilder<ParameterResource> parameter, CancellationToken cancellationToken)
{
    var value = await parameter.Resource.GetValueAsync(cancellationToken)
        ?? throw new InvalidOperationException($"{parameter.Resource.Name} parametresi boş!");

    return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
