namespace PSP.CONTRACTS.ApiKeys;

public sealed record ListApiKeysRequest;

public sealed record ListApiKeysResponse(IReadOnlyList<ApiKeyResponse> Items);

public sealed record ApiKeyResponse(Guid Id, string Prefix, DateTimeOffset CreatedAt, DateTimeOffset? RevokedAt);
