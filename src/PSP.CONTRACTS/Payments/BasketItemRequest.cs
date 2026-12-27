using System.ComponentModel.DataAnnotations;

namespace PSP.CONTRACTS.Payments;

public sealed record BasketItemRequest
{
    public string ItemId { get; init; } = null!;
    public string Name { get; init; } = null!;
    [Required]
    public ItemType? ItemType { get; init; }
    [Range(1, 1000)]
    public int Quantity { get; init; }
    [Range(typeof(long), "1", "1000000000")]
    public long UnitPrice { get; init; }
}