using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.Merchants;

namespace PSP.APPLICATION.Merchants;

public sealed class UpdateMerchantDetailsOperation : IOperation<UpdateMerchantDetailsRequest, MerchantDetailsResponse>
{
    private readonly IMerchantRepository _merchantRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly CurrentMerchant _currentMerchant;
    private readonly TimeProvider _timeProvider;

    public UpdateMerchantDetailsOperation(IMerchantRepository merchantRepository, IUnitOfWork unitOfWork,
        CurrentMerchant currentMerchant, TimeProvider timeProvider)
    {
        _merchantRepository = merchantRepository;
        _unitOfWork = unitOfWork;
        _currentMerchant = currentMerchant;
        _timeProvider = timeProvider;
    }

    public async Task<MerchantDetailsResponse?> ExecuteAsync(UpdateMerchantDetailsRequest request, CancellationToken cancellationToken)
    {
        var merchant = await _merchantRepository.GetByIdWithDetailsAsync(_currentMerchant.RequiredId, cancellationToken);
        if (merchant is null)
            return null;

        merchant.UpdateDetails(request.LegalName, request.Email, request.Phone, request.Mcc,
            request.AddressLine, request.District, request.City, request.PostalCode, request.CountryCode,
            _timeProvider.GetUtcNow());

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return merchant.Details!.ToResponse();
    }
}
