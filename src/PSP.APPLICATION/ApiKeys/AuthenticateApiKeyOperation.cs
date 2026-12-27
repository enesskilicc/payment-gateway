using Microsoft.Extensions.Logging;
using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.ApiKeys;
using PSP.DOMAIN.Enums;

namespace PSP.APPLICATION.ApiKeys;

public sealed class AuthenticateApiKeyOperation : IOperation<AuthenticateApiKeyRequest, AuthenticateApiKeyResponse>
{
    private readonly IApiKeyRepository _apiKeyRepository;
    private readonly IMerchantRepository _merchantRepository;
    private readonly ILogger<AuthenticateApiKeyOperation> _logger;

    public AuthenticateApiKeyOperation(IApiKeyRepository apiKeyRepository, IMerchantRepository merchantRepository,
        ILogger<AuthenticateApiKeyOperation> logger)
    {
        _apiKeyRepository = apiKeyRepository;
        _merchantRepository = merchantRepository;
        _logger = logger;
    }

    public async Task<AuthenticateApiKeyResponse?> ExecuteAsync(AuthenticateApiKeyRequest request, CancellationToken cancellationToken)
    {
        var apiKey = await _apiKeyRepository.GetByHashAsync(request.KeyHash, cancellationToken);

        if (apiKey is null)
            return null;

        if (apiKey.RevokedAt is not null)
        {
            _logger.LogWarning("İptal edilmiş API key kullanıldı! Prefix: {Prefix}, MerchantId: {MerchantId}",
                apiKey.Prefix, apiKey.MerchantId);
            return null;
        }

        var merchant = await _merchantRepository.GetByIdAsync(apiKey.MerchantId, cancellationToken);

        if (merchant is null || merchant.Status == MerchantStatus.Deleted)
            return null;

        return new AuthenticateApiKeyResponse(merchant.Id);
    }
}
