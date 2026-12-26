using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace PSP.INTEGRATION.TEST;

public class AuthorizationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string KeyId = "0197a000-0000-7000-8000-000000000001";

    [Theory]
    [InlineData("anonymous", HttpStatusCode.Unauthorized)]
    [InlineData("api-key", HttpStatusCode.Unauthorized)]
    [InlineData("bad-token", HttpStatusCode.Unauthorized)]
    [InlineData("no-role", HttpStatusCode.Forbidden)]
    [InlineData("merchant-viewer", HttpStatusCode.Forbidden)]
    [InlineData("merchant-admin", HttpStatusCode.Forbidden)]
    [InlineData("ops-with-merchant", HttpStatusCode.Forbidden)]
    [InlineData("ops-specialist", HttpStatusCode.BadRequest)]
    [InlineData("ops-manager", HttpStatusCode.BadRequest)]
    public Task Merchant_creation_reaches_validation_only_for_ops(string caller, HttpStatusCode expected) =>
        AssertStatus("POST", "/api/merchants", caller, expected);

    [Theory]
    [InlineData("GET", "/api/merchants/" + KeyId, "anonymous", HttpStatusCode.Unauthorized)]
    [InlineData("GET", "/api/merchants/" + KeyId, "merchant-admin", HttpStatusCode.Forbidden)]
    [InlineData("GET", "/api/merchants/" + KeyId, "ops-specialist", HttpStatusCode.NotFound)]
    [InlineData("PUT", "/api/merchants/me/details", "api-key", HttpStatusCode.Unauthorized)]
    [InlineData("PUT", "/api/merchants/me/details", "merchant-viewer", HttpStatusCode.Forbidden)]
    [InlineData("PUT", "/api/merchants/me/details", "merchant-admin", HttpStatusCode.BadRequest)]
    [InlineData("GET", "/api/merchants/me/api-keys", "api-key", HttpStatusCode.Unauthorized)]
    [InlineData("GET", "/api/merchants/me/api-keys", "ops-manager", HttpStatusCode.Forbidden)]
    [InlineData("GET", "/api/merchants/me/api-keys", "merchant-viewer", HttpStatusCode.OK)]
    [InlineData("POST", "/api/merchants/me/api-keys", "merchant-viewer", HttpStatusCode.Forbidden)]
    [InlineData("DELETE", "/api/merchants/me/api-keys/" + KeyId, "merchant-viewer", HttpStatusCode.Forbidden)]
    [InlineData("POST", "/api/payments", "anonymous", HttpStatusCode.Unauthorized)]
    [InlineData("POST", "/api/payments", "merchant-viewer", HttpStatusCode.Forbidden)]
    [InlineData("POST", "/api/payments", "ops-manager", HttpStatusCode.Forbidden)]
    [InlineData("POST", "/api/payments", "merchant-admin", HttpStatusCode.BadRequest)]
    [InlineData("POST", "/api/payments", "api-key", HttpStatusCode.BadRequest)]
    [InlineData("GET", "/api/health", "anonymous", HttpStatusCode.OK)]
    public Task Endpoint_applies_its_policy(string method, string path, string caller, HttpStatusCode expected) =>
        AssertStatus(method, path, caller, expected);

    [Fact]
    public async Task Payment_operation_without_idempotency_key_is_rejected()
    {
        using var response = await Send("POST", $"/api/payments/{KeyId}/confirm", "api-key");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("idempotency_key_required", problem.GetProperty("code").GetString());
    }

    [Fact]
    public void Every_action_names_a_policy_or_is_explicitly_anonymous()
    {
        var actions = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .Where(endpoint => endpoint.Metadata.GetMetadata<ControllerActionDescriptor>() is not null)
            .ToList();

        var unprotected = actions
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null)
            .Where(endpoint => endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().All(data => data.Policy is null))
            .Select(endpoint => endpoint.DisplayName);

        Assert.NotEmpty(actions);
        Assert.Empty(unprotected);
    }

    private async Task AssertStatus(string method, string path, string caller, HttpStatusCode expected)
    {
        using var response = await Send(method, path, caller);
        Assert.Equal(expected, response.StatusCode);
    }

    private async Task<HttpResponseMessage> Send(string method, string path, string caller)
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (method is "POST" or "PUT")
            request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        var token = caller switch
        {
            "anonymous" => null,
            "api-key" => factory.PlainApiKey,
            "bad-token" => "not.a.token",
            "no-role" => factory.CreateToken(withMerchant: true),
            "ops-with-merchant" => factory.CreateToken(withMerchant: true, "ops-manager"),
            _ => factory.CreateToken(withMerchant: caller.StartsWith("merchant-"), caller)
        };
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await client.SendAsync(request);
    }
}
