using System.ComponentModel.DataAnnotations;

namespace PSP.API.Idempotency;

public class IdempotencyOptions
{
    [Required]
    public string HashKey { get; set; } = null!;
}