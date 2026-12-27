namespace PSP.CONTRACTS.Merchants;

public sealed record GetMerchantResponse(Guid Id,string Name,string Status,DateTimeOffset CreatedAt);