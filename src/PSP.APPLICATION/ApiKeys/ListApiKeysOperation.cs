using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.ApiKeys;

namespace PSP.APPLICATION.ApiKeys;

public sealed class ListApiKeysOperation : IOperation<ListApiKeysRequest, ListApiKeysResponse>
{
    private readonly IApiKeyRepository _apiKeyRepository;
    private readonly CurrentMerchant _currentMerchant;

    public ListApiKeysOperation(IApiKeyRepository apiKeyRepository, CurrentMerchant currentMerchant)
    {
        _apiKeyRepository = apiKeyRepository;
        _currentMerchant = currentMerchant;
    }

    public async Task<ListApiKeysResponse?> ExecuteAsync(ListApiKeysRequest request, CancellationToken cancellationToken)
    {
        var apiKeys = await _apiKeyRepository.ListByMerchantAsync(_currentMerchant.RequiredId, cancellationToken);

        return new ListApiKeysResponse(apiKeys
            .Select(x => new ApiKeyResponse(x.Id, x.Prefix, x.CreatedAt, x.RevokedAt))
            .ToList());
    }
}
