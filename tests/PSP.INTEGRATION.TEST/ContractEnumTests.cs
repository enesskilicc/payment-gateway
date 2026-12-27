using Contracts = PSP.CONTRACTS.Payments;
using Domain = PSP.DOMAIN.Enums;

namespace PSP.INTEGRATION.TEST;

public class ContractEnumTests
{
    [Theory]
    [InlineData(typeof(Contracts.CaptureMethod), typeof(Domain.CaptureMethod))]
    [InlineData(typeof(Contracts.ItemType), typeof(Domain.ItemType))]
    [InlineData(typeof(Contracts.PaymentChannel), typeof(Domain.PaymentChannel))]
    [InlineData(typeof(Contracts.PaymentMethod), typeof(Domain.PaymentMethod))]
    [InlineData(typeof(Contracts.PaymentStatus), typeof(Domain.PaymentStatus))]
    public void Contract_enum_matches_domain_enum(Type contract, Type domain) =>
        Assert.Equal(Enum.GetNames(domain), Enum.GetNames(contract));
}
