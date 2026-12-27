using PSP.CONTRACTS;
using PSP.DOMAIN.Exceptions;

namespace PSP.APPLICATION.Abstractions;

public sealed class CurrentMerchant
{
    public Guid? Id { get; set; }

    public Guid RequiredId => Id ?? throw new DomainValidationException(ErrorCodes.MerchantRequired,
        "Bu işlem için işyeri bilgisi zorunludur!");
}
