using PSP.APPLICATION.Abstractions;
using PSP.DOMAIN.Models;

namespace PSP.APPLICATION.Merchants
{
    public sealed class MerchantService
    {
        private readonly IMerchantRepository _merchantRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public MerchantService(IMerchantRepository merchantRepository, IUnitOfWork unitOfWork,
            TimeProvider timeProvider)
        {
            _merchantRepository = merchantRepository;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }


        public async Task<MerchantResponse> CreateAsync(CreateMerchantRequest createMerchantRequest,
            CancellationToken cancellationToken)
        {
            var merchant = new Merchant(createMerchantRequest.MerchantName, _timeProvider.GetUtcNow());

            await _merchantRepository.AddAsync(merchant, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MerchantResponse.FromDomain(merchant);
        }


        public async Task<MerchantResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            var merchant = await _merchantRepository.GetByIdAsync(id, cancellationToken);
            if (merchant is null)
                return null;

            return MerchantResponse.FromDomain(merchant);
        }

        public async Task<MerchantDetailsResponse?> GetDetailsAsync(Guid merchantId,
            CancellationToken cancellationToken)
        {
            var merchant = await _merchantRepository.GetByIdWithDetailsAsync(merchantId, cancellationToken);
            if (merchant?.Details is null)
                return null;

            return MerchantDetailsResponse.FromDomain(merchant.Details);
        }

        public async Task<MerchantDetailsResponse?> UpdateDetailsAsync(Guid merchantId,
            UpdateMerchantDetailsRequest request, CancellationToken cancellationToken)
        {
            var merchant = await _merchantRepository.GetByIdWithDetailsAsync(merchantId, cancellationToken);
            if (merchant is null)
                return null;
            
            merchant.UpdateDetails(request.LegalName, request.Email, request.Phone, request.Mcc,
                request.AddressLine, request.District, request.City, request.PostalCode, request.CountryCode,
                _timeProvider.GetUtcNow());
            
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return MerchantDetailsResponse.FromDomain(merchant.Details!);
        }
    }
}