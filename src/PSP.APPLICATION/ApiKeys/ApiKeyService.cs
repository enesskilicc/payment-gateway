using PSP.APPLICATION.Abstractions;
using PSP.DOMAIN.Models;

namespace PSP.APPLICATION.ApiKeys
{
    public sealed class ApiKeyService
    {
        private readonly IApiKeyRepository _apiKeyRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMerchantRepository _merchantRepository;
        private readonly TimeProvider _timeProvider;


        public ApiKeyService(IApiKeyRepository apiKeyRepository, IUnitOfWork unitOfWork, IMerchantRepository merchantRepository,
            TimeProvider timeProvider)
        {
            _apiKeyRepository = apiKeyRepository;
            _unitOfWork = unitOfWork;
            _merchantRepository = merchantRepository;
            _timeProvider = timeProvider;
        }


        public async Task<CreateApiKeyResponse?> CreateAsync(Guid merchantId, CancellationToken cancellationToken)
        {
            var merchant = await _merchantRepository.GetByIdAsync(merchantId, cancellationToken);

            if (merchant is null)
                return null;

            merchant.EnsureActive();

            var (apiKey, plainKey) = ApiKey.Generate(merchant.Id, _timeProvider.GetUtcNow());

            await _apiKeyRepository.AddAsync(apiKey, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return new CreateApiKeyResponse(apiKey.Id, plainKey, apiKey.Prefix, apiKey.CreatedAt);
        }

        public async Task<bool> RevokeAsync(Guid keyId, Guid merchantId, CancellationToken cancellationToken)
        {
            var apiKey = await _apiKeyRepository.GetByIdAsync(keyId,merchantId,cancellationToken);

            if (apiKey is null)
                return false;

            apiKey.Revoke(_timeProvider.GetUtcNow());
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }

        public async Task<IReadOnlyList<ApiKeyResponse>> ListAsync(Guid merchantId, CancellationToken cancellationToken)
        {
            var list = await _apiKeyRepository.ListByMerchantAsync(merchantId, cancellationToken);

            return list.Select(ApiKeyResponse.FromDomain).ToList();
        }
    }
}
