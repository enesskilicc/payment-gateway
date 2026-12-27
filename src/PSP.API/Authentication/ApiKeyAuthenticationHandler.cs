using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using PSP.CONTRACTS;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;

namespace PSP.API.Authentication
{
    public sealed class ApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "ApiKey";
        public const string MerchantIdClaim = "merchant_id";
        private readonly CoreClient _coreClient;

        public ApiKeyAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger, UrlEncoder encoder, CoreClient coreClient)
        : base(options, logger, encoder)
        {
            _coreClient = coreClient;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            string? header = Request.Headers.Authorization;
            if (string.IsNullOrEmpty(header) || !header.StartsWith("Bearer ", StringComparison.Ordinal))
                return AuthenticateResult.NoResult();

            var plainKey = header["Bearer ".Length..].Trim();
            var keyHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(plainKey)));
            var response = await _coreClient.AuthenticateApiKeyAsync(keyHash, Context.RequestAborted);
            if (response is null)
                return AuthenticateResult.Fail("Geçersiz API key.");

            var identity = new ClaimsIdentity(
                [new Claim(MerchantIdClaim, response.MerchantId.ToString())], SchemeName);
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
            return AuthenticateResult.Success(ticket);
        }

        protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            Response.Headers.WWWAuthenticate = "Bearer";

            var problemDetailsService = Context.RequestServices.GetRequiredService<IProblemDetailsService>();
            await problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = Context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Title = "Kimlik doğrulama başarısız!",
                    Detail = "Geçerli bir API key gönderilmedi.",
                    Extensions = { ["code"] = "invalid_api_key" }
                }
            });
        }
    }
}
