using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

var keycloakAdminPassword = AddGeneratedSecret("keycloak-admin-password");
var webClientSecret = AddGeneratedSecret("enespay-web-client-secret");
var devUserPassword = AddGeneratedSecret("dev-user-password");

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

var api = builder.AddDotnetProject("psp-api", "../PSP.API/PSP.API.csproj", options => options.LaunchProfileName = "https")
    .WithEnvironment("Keycloak__Authority", authority)
    .WithHttpHealthCheck("/api/health")
    .WaitFor(keycloak);

builder.AddDotnetProject("psp-web", "../PSP.WEB/PSP.WEB.csproj", options => options.LaunchProfileName = "https")
    .WithEnvironment("Keycloak__Authority", authority)
    .WithEnvironment("Keycloak__ClientSecret", webClientSecret)
    .WithEnvironment("PspApi__BaseUrl", ReferenceExpression.Create($"{api.GetEndpoint("https")}/api/"))
    .WaitFor(api);

builder.Build().Run();

IResourceBuilder<ParameterResource> AddGeneratedSecret(string name) =>
    builder.AddParameter(name, new GenerateParameterDefault { MinLength = 24, Special = false }, secret: true, persist: true);
