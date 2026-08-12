using Nop.Core;

namespace NopStation.Plugin.Misc.BookingSystem.Domains;

/// <summary>
/// Soft-locks inventory while a slot is in a shopping cart, then expires if checkout is not completed.
/// </summary>
public class BookingCartHold : BaseEntity
{
    public int CustomerId { get; set; }

    public int StoreId { get; set; }

    public int ProductId { get; set; }

    public int BookingProductConfigId { get; set; }

    public int? ShoppingCartItemId { get; set; }

    public DateTime StartDateTimeUtc { get; set; }

    public DateTime EndDateTimeUtc { get; set; }

    public int Quantity { get; set; } = 1;

    public DateTime CreatedOnUtc { get; set; }

    public DateTime ExpiresAtUtc { get; set; }
}
