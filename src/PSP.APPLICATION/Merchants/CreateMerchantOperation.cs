using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS.Merchants;
using PSP.DOMAIN.Models;

namespace PSP.APPLICATION.Merchants;

public sealed class CreateMerchantOperation : IOperation<CreateMerchantRequest, CreateMerchantResponse>
{
    private readonly IMerchantRepository _merchantRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public CreateMerchantOperation(IMerchantRepository merchantRepository, IUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _merchantRepository = merchantRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<CreateMerchantResponse?> ExecuteAsync(CreateMerchantRequest request, CancellationToken cancellationToken)
    {
        var merchant = new Merchant(request.MerchantName, _timeProvider.GetUtcNow());

        await _merchantRepository.AddAsync(merchant, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new CreateMerchantResponse(merchant.Id, merchant.Name, merchant.Status.ToString(), merchant.CreatedAt);
    }
}
