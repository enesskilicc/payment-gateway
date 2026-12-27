namespace PSP.CONTRACTS.ApiKeys;

public sealed record AuthenticateApiKeyRequest(string KeyHash);

public sealed record AuthenticateApiKeyResponse(Guid MerchantId);
