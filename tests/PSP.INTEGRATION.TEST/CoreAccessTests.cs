using System.Net;
using System.Text;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace PSP.INTEGRATION.TEST;

public class CoreAccessTests(CoreFactory factory) : IClassFixture<CoreFactory>
{
    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("unknown-service-key", HttpStatusCode.Unauthorized)]
    [InlineData(CoreFactory.NoPermissionKey, HttpStatusCode.Forbidden)]
    public async Task Every_operation_rejects_callers_without_permission(string? serviceKey, HttpStatusCode expected)
    {
        await Task.WhenAll(Operations().Select(async operation =>
            Assert.Equal((operation, expected), (operation, await CallAsync(operation, serviceKey)))));
    }

    [Fact]
    public async Task Every_operation_is_open_to_at_least_one_service()
    {
        await Task.WhenAll(Operations().Select(async operation =>
        {
            var statuses = await Task.WhenAll(CoreFactory.ServiceKeys.Values.Select(key => CallAsync(operation, key)));

            Assert.True(statuses.Any(status => status is not (HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)),
                $"{operation} is not open to any service");
        }));
    }

    private List<string> Operations()
    {
        var operations = factory.Services.GetServices<EndpointDataSource>()
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Select(endpoint => endpoint.RoutePattern.RawText!)
            .Where(route => route.StartsWith("/core/"))
            .Distinct()
            .ToList();

        Assert.NotEmpty(operations);
        return operations;
    }

    private async Task<HttpStatusCode> CallAsync(string operation, string? serviceKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, operation);
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        if (serviceKey is not null)
            request.Headers.Add("X-Service-Key", serviceKey);

        using var response = await factory.CreateClient().SendAsync(request);
        return response.StatusCode;
    }
}
