using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.Merchants;

namespace PSP.APPLICATION.Merchants;

public sealed class GetMerchantDetailsOperation : IOperation<GetMerchantDetailsRequest, MerchantDetailsResponse>
{
    private readonly IMerchantRepository _merchantRepository;
    private readonly CurrentMerchant _currentMerchant;

    public GetMerchantDetailsOperation(IMerchantRepository merchantRepository, CurrentMerchant currentMerchant)
    {
        _merchantRepository = merchantRepository;
        _currentMerchant = currentMerchant;
    }

    public async Task<MerchantDetailsResponse?> ExecuteAsync(GetMerchantDetailsRequest request, CancellationToken cancellationToken)
    {
        var merchant = await _merchantRepository.GetByIdWithDetailsAsync(_currentMerchant.RequiredId, cancellationToken);

        return merchant?.Details?.ToResponse();
    }
}
