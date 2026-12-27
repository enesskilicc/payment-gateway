namespace PSP.CONTRACTS.Idempotency;

public sealed record CompleteIdempotentRequestRequest(Guid RecordId, int ResponseStatusCode, string ResponseBody);

public sealed record CompleteIdempotentRequestResponse(Guid RecordId);
