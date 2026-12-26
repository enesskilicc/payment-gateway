using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;

namespace PSP.API.Authentication;

public static class AuthorizationPolicies
{
    public const string MerchantApi = "MerchantApi";
    public const string MerchantPanelRead = "MerchantPanelRead";
    public const string MerchantPanelWrite = "MerchantPanelWrite";
    public const string MerchantApiOrPanelRead = "MerchantApiOrPanelRead";
    public const string MerchantApiOrPanelWrite = "MerchantApiOrPanelWrite";
    public const string Ops = "Ops";
    public const string OpsManager = "OpsManager";

    private static readonly string[] PanelReaders = [Roles.MerchantAdmin, Roles.MerchantViewer];
    private static readonly string[] PanelWriters = [Roles.MerchantAdmin];

    public static IServiceCollection AddPspAuthorization(this IServiceCollection services)
    {
        var denyAll = new AuthorizationPolicyBuilder().RequireAssertion(_ => false).Build();

        services.AddAuthorizationBuilder()
            .SetDefaultPolicy(denyAll)
            .SetFallbackPolicy(denyAll)
            .AddPolicy(MerchantApi, policy => policy
                .AddAuthenticationSchemes(ApiKeyAuthenticationHandler.SchemeName)
                .RequireClaim(ApiKeyAuthenticationHandler.MerchantIdClaim))
            .AddPolicy(MerchantPanelRead, policy => RequirePanel(policy, PanelReaders))
            .AddPolicy(MerchantPanelWrite, policy => RequirePanel(policy, PanelWriters))
            .AddPolicy(MerchantApiOrPanelRead, policy => RequireApiKeyOrPanel(policy, PanelReaders))
            .AddPolicy(MerchantApiOrPanelWrite, policy => RequireApiKeyOrPanel(policy, PanelWriters))
            .AddPolicy(Ops, policy => RequireOps(policy, Roles.OpsSpecialist, Roles.OpsManager))
            .AddPolicy(OpsManager, policy => RequireOps(policy, Roles.OpsManager));

        return services;
    }

    private static void RequirePanel(AuthorizationPolicyBuilder policy, string[] roles) => policy
        .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
        .RequireClaim(ApiKeyAuthenticationHandler.MerchantIdClaim)
        .RequireRole(roles);

    private static void RequireApiKeyOrPanel(AuthorizationPolicyBuilder policy, string[] roles) => policy
        .RequireAuthenticatedUser()
        .RequireClaim(ApiKeyAuthenticationHandler.MerchantIdClaim)
        .RequireAssertion(context =>
            context.User.Identity?.AuthenticationType == ApiKeyAuthenticationHandler.SchemeName
            || roles.Any(context.User.IsInRole));

    private static void RequireOps(AuthorizationPolicyBuilder policy, params string[] roles) => policy
        .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
        .RequireRole(roles)
        .RequireAssertion(context =>
            !context.User.HasClaim(claim => claim.Type == ApiKeyAuthenticationHandler.MerchantIdClaim));
}
