using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.ApiKeys;

namespace PSP.APPLICATION.ApiKeys;

public sealed class RevokeApiKeyOperation : IOperation<RevokeApiKeyRequest, RevokeApiKeyResponse>
{
    private readonly IApiKeyRepository _apiKeyRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly CurrentMerchant _currentMerchant;
    private readonly TimeProvider _timeProvider;

    public RevokeApiKeyOperation(IApiKeyRepository apiKeyRepository, IUnitOfWork unitOfWork,
        CurrentMerchant currentMerchant, TimeProvider timeProvider)
    {
        _apiKeyRepository = apiKeyRepository;
        _unitOfWork = unitOfWork;
        _currentMerchant = currentMerchant;
        _timeProvider = timeProvider;
    }

    public async Task<RevokeApiKeyResponse?> ExecuteAsync(RevokeApiKeyRequest request, CancellationToken cancellationToken)
    {
        var apiKey = await _apiKeyRepository.GetByIdAsync(request.KeyId, _currentMerchant.RequiredId, cancellationToken);

        if (apiKey is null)
            return null;

        apiKey.Revoke(_timeProvider.GetUtcNow());
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new RevokeApiKeyResponse(apiKey.Id);
    }
}
