using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PSP.CONTRACTS;
using PSP.CONTRACTS.Idempotency;

namespace PSP.INTEGRATION.TEST;

public class SystemTests(SystemFixture system) : IClassFixture<SystemFixture>
{
    [DockerFact]
    public async Task Payment_lifecycle_runs_through_core()
    {
        var (_, api) = await system.CreateMerchantAsync();
        var id = await CreatePaymentAsync(api);

        Assert.Equal("Authorized", await StatusAsync(await PostAsync(api, $"{id}/confirm")));
        Assert.Equal("Captured", await StatusAsync(await PostAsync(api, $"{id}/capture", new { })));
        Assert.Equal("PartiallyRefunded", await StatusAsync(await PostAsync(api, $"{id}/refund", new { amount = 4000 })));

        var payment = await api.GetFromJsonAsync<JsonElement>($"/api/payments/{id}");
        Assert.Equal(4000, payment.GetProperty("refundedAmount").GetInt64());
        var list = await api.GetFromJsonAsync<JsonElement>("/api/payments?status=PartiallyRefunded&merchantOrderId=order-1");
        Assert.Equal(1, list.GetProperty("totalCount").GetInt32());
    }

    [DockerFact]
    public async Task Repeated_request_gets_the_first_answer()
    {
        var (_, api) = await system.CreateMerchantAsync();

        using var first = await PostAsync(api, "", Payment("order-1"), "same-key");
        using var repeated = await PostAsync(api, "", Payment("order-1"), "same-key");
        using var different = await PostAsync(api, "", Payment("order-2"), "same-key");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, repeated.StatusCode);
        Assert.Equal(await first.Content.ReadAsStringAsync(), await repeated.Content.ReadAsStringAsync());
        Assert.True(repeated.Headers.Contains("Idempotent-Replayed"));
        await AssertProblemAsync(different, HttpStatusCode.UnprocessableEntity, "idempotency_key_reused");
    }

    [DockerFact]
    public async Task Rejected_operation_keeps_its_code_and_frees_the_key()
    {
        var (merchantId, api) = await system.CreateMerchantAsync();
        var id = await CreatePaymentAsync(api);

        using var response = await PostAsync(api, $"{id}/refund", new { amount = 1 }, "refund-key");

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "payment_not_refundable");
        Assert.False(await system.QueryAsync(context =>
            context.IdempotencyRecords.AnyAsync(x => x.MerchantId == merchantId && x.Key == "refund-key")));
    }

    [DockerFact]
    public async Task Concurrent_full_refunds_pay_back_once()
    {
        var (_, api) = await system.CreateMerchantAsync();
        var id = await CreatePaymentAsync(api);
        await PostAsync(api, $"{id}/confirm");
        await PostAsync(api, $"{id}/capture", new { });

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => PostAsync(api, $"{id}/refund", new { amount = 10000 })));

        Assert.Equal(1, responses.Count(x => x.StatusCode == HttpStatusCode.OK));
        Assert.Equal(4, responses.Count(x => x.StatusCode == HttpStatusCode.Conflict));
    }

    [DockerFact]
    public async Task Merchant_cannot_see_or_change_another_merchants_records()
    {
        var (ownerId, owner) = await system.CreateMerchantAsync();
        var (otherId, other) = await system.CreateMerchantAsync();
        var id = await CreatePaymentAsync(owner);
        var key = (await system.Core.ListApiKeysAsync(ownerId, CancellationToken.None)).Items.Single();

        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/payments/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(other, $"{id}/confirm")).StatusCode);
        Assert.Null(await system.Core.RevokeApiKeyAsync(otherId, key.Id, CancellationToken.None));
    }

    [DockerFact]
    public async Task Revoked_key_is_rejected()
    {
        var (merchantId, api) = await system.CreateMerchantAsync();
        var key = (await system.Core.ListApiKeysAsync(merchantId, CancellationToken.None)).Items.Single();

        await system.Core.RevokeApiKeyAsync(merchantId, key.Id, CancellationToken.None);

        Assert.Equal(HttpStatusCode.Unauthorized, (await api.GetAsync("/api/payments")).StatusCode);
    }

    [DockerFact]
    public async Task Simultaneous_identical_requests_have_one_winner()
    {
        var (merchantId, _) = await system.CreateMerchantAsync();
        var request = new BeginIdempotentRequestRequest("race", SystemFixture.NewHash());

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
            system.Core.BeginIdempotentRequestAsync(merchantId, request, CancellationToken.None)));

        Assert.Equal(1, results.Count(x => x.Outcome == IdempotencyOutcome.Acquired));
        Assert.Equal(9, results.Count(x => x.Outcome == IdempotencyOutcome.InProgress));
    }

    [DockerFact]
    public async Task Failed_operation_leaves_nothing_behind()
    {
        var (merchantId, _) = await system.CreateMerchantAsync();
        var begun = await system.Core.BeginIdempotentRequestAsync(merchantId,
            new BeginIdempotentRequestRequest("rollback", SystemFixture.NewHash()), CancellationToken.None);
        await system.QueryAsync(context => context.IdempotencyRecords.Where(x => x.Id == begun.RecordId)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.ExpiresAt, DateTimeOffset.UnixEpoch)));

        var tooLongHash = new string('A', 65);
        await Assert.ThrowsAsync<CoreException>(() => system.Core.BeginIdempotentRequestAsync(merchantId,
            new BeginIdempotentRequestRequest("rollback", tooLongHash), CancellationToken.None));

        Assert.True(await system.QueryAsync(context => context.IdempotencyRecords.AnyAsync(x => x.Id == begun.RecordId)));
    }

    private static async Task<Guid> CreatePaymentAsync(HttpClient api)
    {
        using var response = await PostAsync(api, "", Payment("order-1"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient api, string path, object? body = null, string? key = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/payments/{path}".TrimEnd('/'));
        request.Headers.Add("Idempotency-Key", key ?? Guid.NewGuid().ToString());
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return await api.SendAsync(request);
    }

    private static async Task<string?> StatusAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString();
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal(code, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    private static object Payment(string orderId)
    {
        var address = new
        {
            contactName = "Ali Veli", addressLine1 = "Cadde 1", district = "Şişli", city = "İstanbul",
            countryCode = "TR", postalCode = "34000"
        };

        return new
        {
            merchantOrderId = orderId, amount = 10000, currency = "TRY", installmentCount = 1,
            paymentMethod = new
            {
                type = "Card",
                card = new { cardHolderName = "Ali Veli", cardNumber = "4242424242424242", expiryYear = 2030, expiryMonth = 12, cvv = "123" }
            },
            customer = new { firstName = "Ali", lastName = "Veli", email = "ali@example.test" },
            billingAddress = address,
            shippingAddress = address,
            basketItems = new[] { new { itemId = "1", name = "Çiçek", itemType = "Physical", quantity = 1, unitPrice = 10000 } }
        };
    }
}
