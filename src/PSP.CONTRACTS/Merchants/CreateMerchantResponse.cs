namespace PSP.CONTRACTS.Merchants;

public sealed record CreateMerchantResponse(Guid Id, string Name, string Status, DateTimeOffset CreatedAt);
