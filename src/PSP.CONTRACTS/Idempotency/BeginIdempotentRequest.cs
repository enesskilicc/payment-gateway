using System.Text.Json.Serialization;

namespace PSP.CONTRACTS.Idempotency;

public sealed record BeginIdempotentRequestRequest(string Key, string RequestHash);

public sealed record BeginIdempotentRequestResponse(
    IdempotencyOutcome Outcome,
    Guid? RecordId = null,
    int? ResponseStatusCode = null,
    string? ResponseBody = null);

[JsonConverter(typeof(JsonStringEnumConverter<IdempotencyOutcome>))]
public enum IdempotencyOutcome
{
    Acquired = 1,
    InProgress = 2,
    KeyReused = 3,
    Completed = 4
}
