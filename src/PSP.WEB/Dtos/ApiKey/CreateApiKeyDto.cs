namespace PSP.WEB.Dtos.ApiKey;

public sealed  record CreatedApiKeyDto(Guid Id, string ApiKey, string Prefix, DateTimeOffset CreatedAt);