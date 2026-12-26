namespace PSP.WEB.Dtos.ApiKey;

public sealed record ApiKeyDto(
    Guid Id,
    string Prefix,
    DateTimeOffset CreatedAt,
    DateTimeOffset? RevokedAt
);