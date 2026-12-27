namespace PSP.CONTRACTS.ApiKeys;

public sealed record CreateApiKeyRequest;

public sealed record CreateApiKeyResponse(Guid Id, string ApiKey, string Prefix, DateTimeOffset CreatedAt);
