extern alias core;

using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PSP.CONTRACTS;
using PSP.CONTRACTS.Merchants;
using PSP.INFRASTRUCTURE.Persistence;
using Testcontainers.MsSql;

namespace PSP.INTEGRATION.TEST;

public sealed class SystemFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _database = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
    private CoreFactory _core = null!;
    private ApiFactory _api = null!;

    public CoreClient Core { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        if (new DockerFactAttribute().Skip is not null)
            return;

        await _database.StartAsync();
        _core = new CoreFactory { ConnectionString = _database.GetConnectionString().Replace("Database=master", "Database=psp") };
        await QueryAsync(async context =>
        {
            await context.Database.MigrateAsync();
            await context.Database.ExecuteSqlRawAsync("ALTER DATABASE CURRENT SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE");
            return true;
        });

        var client = _core.CreateClient();
        client.DefaultRequestHeaders.Add(CoreHeaders.ServiceKey, CoreFactory.ServiceKeys["Api"]);
        Core = new CoreClient(client);
        _api = new ApiFactory { CoreHandler = () => _core.Server.CreateHandler() };
    }

    public async Task DisposeAsync()
    {
        if (_api is not null)
            await _api.DisposeAsync();
        if (_core is not null)
            await _core.DisposeAsync();
        await _database.DisposeAsync();
    }

    public async Task<(Guid MerchantId, HttpClient Api)> CreateMerchantAsync()
    {
        var merchant = await Core.CreateMerchantAsync(new CreateMerchantRequest("Şişli Çiçekçilik"), CancellationToken.None);
        var apiKey = await Core.CreateApiKeyAsync(merchant.Id, CancellationToken.None);

        var client = _api.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey!.ApiKey);
        return (merchant.Id, client);
    }

    public async Task<T> QueryAsync<T>(Func<PspDbContext, Task<T>> query)
    {
        await using var scope = _core.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<PspDbContext>());
    }

    public static string NewHash() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
}
