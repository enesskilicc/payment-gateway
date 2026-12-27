using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.ApiKeys;
using PSP.DOMAIN.Models;

namespace PSP.APPLICATION.ApiKeys;

public sealed class CreateApiKeyOperation : IOperation<CreateApiKeyRequest, CreateApiKeyResponse>
{
    private readonly IApiKeyRepository _apiKeyRepository;
    private readonly IMerchantRepository _merchantRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly CurrentMerchant _currentMerchant;
    private readonly TimeProvider _timeProvider;

    public CreateApiKeyOperation(IApiKeyRepository apiKeyRepository, IMerchantRepository merchantRepository,
        IUnitOfWork unitOfWork, CurrentMerchant currentMerchant, TimeProvider timeProvider)
    {
        _apiKeyRepository = apiKeyRepository;
        _merchantRepository = merchantRepository;
        _unitOfWork = unitOfWork;
        _currentMerchant = currentMerchant;
        _timeProvider = timeProvider;
    }

    public async Task<CreateApiKeyResponse?> ExecuteAsync(CreateApiKeyRequest request, CancellationToken cancellationToken)
    {
        var merchant = await _merchantRepository.GetByIdAsync(_currentMerchant.RequiredId, cancellationToken);

        if (merchant is null)
            return null;

        merchant.EnsureActive();

        var (apiKey, plainKey) = ApiKey.Generate(merchant.Id, _timeProvider.GetUtcNow());

        await _apiKeyRepository.AddAsync(apiKey, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new CreateApiKeyResponse(apiKey.Id, plainKey, apiKey.Prefix, apiKey.CreatedAt);
    }
}
