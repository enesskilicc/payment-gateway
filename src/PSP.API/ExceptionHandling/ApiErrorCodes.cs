namespace PSP.API.ExceptionHandling
{
    public static class ApiErrorCodes
    {
        public const string InvalidRequest = "invalid_request";
        public const string IdempotencyKeyRequired = "idempotency_key_required";
        public const string InvalidIdempotencyKey = "invalid_idempotency_key";
        public const string IdempotencyKeyReused = "idempotency_key_reused";
        public const string IdempotencyRequestInProgress  = "idempotency_request_in_progress";
        public const string ConcurrentModification  = "concurrent_modification";
    }
}
