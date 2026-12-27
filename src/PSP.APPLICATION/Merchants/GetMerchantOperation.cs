using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.Merchants;

namespace PSP.APPLICATION.Merchants;

public sealed class GetMerchantOperation : IOperation<GetMerchantRequest,GetMerchantResponse>
{
    private readonly IMerchantRepository _merchantRepository;

    public GetMerchantOperation(IMerchantRepository merchantRepository)
    {
        _merchantRepository = merchantRepository;
    }


    public async Task<GetMerchantResponse?> ExecuteAsync(GetMerchantRequest request,CancellationToken cancellationToken)
    {
        var merchant = await _merchantRepository.GetByIdAsync(request.MerchantId,cancellationToken);

        if (merchant is null)
            return null;
        
        return new GetMerchantResponse(merchant.Id,merchant.Name,merchant.Status.ToString(),merchant.CreatedAt);
    }
}