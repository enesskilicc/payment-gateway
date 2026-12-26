namespace PSP.APPLICATION.Idempotency
{
    public class IdempotencyRecord
    {
        private IdempotencyRecord() { }

        public IdempotencyRecord(Guid merchantId, string key, string requestHash, DateTimeOffset now)
        {
            Id = Guid.CreateVersion7();
            MerchantId = merchantId;
            Key = key;
            RequestHash = requestHash;
            Status = IdempotencyStatus.InProgress;
            CreatedAt = now;
            ExpiresAt = CreatedAt.AddHours(24);
        }
        public Guid Id { get; private set; }
        public Guid MerchantId { get; private set; }
        public string Key { get; private set; }
        public string RequestHash { get; private set; }
        public IdempotencyStatus Status { get; private set; }
        public int? ResponseStatusCode { get; private set; }
        public string? ResponseBody { get; private set; }
        public DateTimeOffset CreatedAt { get; private set; }
        public DateTimeOffset ExpiresAt { get; private set; }


        public void Complete(int statusCode, string body)
        {
            if(Status == IdempotencyStatus.Completed)
                throw new InvalidOperationException("Idempotency kaydı zaten tamamlanmış!");

            ResponseStatusCode = statusCode;
            ResponseBody = body;
            Status = IdempotencyStatus.Completed;
        }
    }
}
