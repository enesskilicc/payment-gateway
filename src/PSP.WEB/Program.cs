using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using PSP.WEB.Services;
using Duende.AccessTokenManagement.OpenIdConnect;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
// --- Kimlik doğrulama: cookie (oturum) + Keycloak OIDC (login) ---
var keycloakAuthority = builder.Configuration["Keycloak:Authority"]
                        ?? throw new InvalidOperationException("Keycloak:Authority ayarı bulunamadı!");
var keycloakClientId = builder.Configuration["Keycloak:ClientId"]
                       ?? throw new InvalidOperationException("Keycloak:ClientId ayarı bulunamadı!");
var keycloakClientSecret = builder.Configuration["Keycloak:ClientSecret"]
                           ?? throw new InvalidOperationException("Keycloak:ClientSecret ayarı bulunamadı! (user-secrets)");

builder.Services.AddAuthentication(options =>
    {
        // Her istekte cookie'ye bak; login gerekirse Keycloak'a git
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
    })
    .AddCookie(options =>
    {
        options.Cookie.Name = "__Host-enespay";
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;
        options.AccessDeniedPath = "/Auth/AccessDenied";
    })
    .AddOpenIdConnect(options =>
    {
        options.Authority = keycloakAuthority;
        options.ClientId = keycloakClientId;
        options.ClientSecret = keycloakClientSecret;
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.UsePkce = true;
        options.SaveTokens = true;
        options.MapInboundClaims = false;
        options.TokenValidationParameters.NameClaimType = "name";
        options.TokenValidationParameters.RoleClaimType = PanelRoles.ClaimType;
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.Scope.Add("email");
    });

builder.Services.AddAuthorizationBuilder()
    .SetDefaultPolicy(new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireRole(PanelRoles.Admin, PanelRoles.Viewer)
        .Build());

var pspApiBaseUrl = builder.Configuration["PspApi:BaseUrl"]
                    ?? throw new InvalidOperationException("PspApi:BaseUrl ayarı bulunamadı!");

builder.Services.AddOpenIdConnectAccessTokenManagement();
builder.Services.AddHttpClient<PspApiClient>(client => client.BaseAddress = new Uri(pspApiBaseUrl))
    .AddUserAccessTokenHandler();


var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
