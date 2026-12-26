using Microsoft.AspNetCore.Mvc;

namespace PSP.API.Idempotency
{
    public class IdempotentAttribute : TypeFilterAttribute
    {
        public IdempotentAttribute() : base(typeof(IdempotencyFilter))
        {
        }
    }
}
