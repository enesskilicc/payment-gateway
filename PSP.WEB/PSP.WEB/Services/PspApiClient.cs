using System.Net;
using System.Net.Http.Json;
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
}