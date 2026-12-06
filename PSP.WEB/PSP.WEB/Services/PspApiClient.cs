using System.Net;
using System.Net.Http.Json;
using PSP.WEB.Dtos.ApiKey;
using PSP.WEB.Dtos.Merchant;
using PSP.WEB.Models;

namespace PSP.WEB.Services;

public sealed class PspApiClient
{
    private readonly HttpClient _httpClient;

    public PspApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }
    
    public async Task<MerchantDetailsDto?> GetMyDetailsAsync(CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync("Merchants/me/details", cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<MerchantDetailsDto>(cancellationToken);
    }

    public async Task<List<ApiKeyDto>?> GetApiKeysAsync(CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync("merchants/me/api-keys", cancellationToken);

        if(response.StatusCode == HttpStatusCode.NotFound)
            return  null;

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<ApiKeyDto>>(cancellationToken);
    }

    public async Task<CreatedApiKeyDto> CreateApiKey(CancellationToken cancellationToken)
    {
        using var response = await _httpClient.PostAsync("merchants/me/api-keys",null,cancellationToken );
        
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<CreatedApiKeyDto>(cancellationToken) ?? throw new InvalidOperationException("API anahtarı oluşturma cevabı boş döndü.");;
    }

    public async Task<bool> RevokeApiKeyAsync(Guid keyId, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.DeleteAsync($"Merchants/me/api-keys/{keyId}",cancellationToken);
        
        if(response.StatusCode == HttpStatusCode.NoContent)
            return  true;
        else
            return false;
    }
}