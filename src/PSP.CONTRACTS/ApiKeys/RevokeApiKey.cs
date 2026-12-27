namespace PSP.CONTRACTS.ApiKeys;

public sealed record RevokeApiKeyRequest(Guid KeyId);

public sealed record RevokeApiKeyResponse(Guid KeyId);
