namespace PSP.CONTRACTS.Idempotency;

public sealed record ReleaseIdempotentRequestRequest(Guid RecordId);

public sealed record ReleaseIdempotentRequestResponse(Guid RecordId);
