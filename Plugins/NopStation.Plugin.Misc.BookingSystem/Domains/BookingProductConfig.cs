using Nop.Core;

namespace NopStation.Plugin.Misc.BookingSystem.Domains;

/// <summary>
/// Represents the booking configuration attached to a nopCommerce product.
/// Any product becomes bookable when one of these records exists for it.
/// </summary>
public class BookingProductConfig : BaseEntity
{
    /// <summary>Gets or sets the product identifier this configuration belongs to</summary>
    public int ProductId { get; set; }

    /// <summary>Gets or sets the booking type identifier</summary>
    public int BookingTypeId { get; set; }

    /// <summary>Gets or sets the booking type</summary>
    public BookingType BookingType
    {
        get => (BookingType)BookingTypeId;
        set => BookingTypeId = (int)value;
    }

    /// <summary>Gets or sets the minimum booking duration (hours for appointments, days for rental/stay). 0 means no minimum.</summary>
    public int MinDuration { get; set; }

    /// <summary>Gets or sets the maximum booking duration. 0 means no maximum.</summary>
    public int MaxDuration { get; set; }

    /// <summary>Gets or sets the minimum notice (hours) required before a booking can start</summary>
    public int LeadTimeHours { get; set; }

    /// <summary>Gets or sets the buffer time (minutes) auto-blocked after each booking for prep/cleaning</summary>
    public int BufferTimeMinutes { get; set; }

    /// <summary>Gets or sets the slot length (minutes) used to generate time-slot grids. 0 means day-granularity.</summary>
    public int SlotLengthMinutes { get; set; }

    /// <summary>Gets or sets the stock/quantity of bookable units available. 0 means driven by linked resources.</summary>
    public int AvailableQuantity { get; set; }

    /// <summary>Gets or sets a value indicating whether the smart waitlist is enabled for this product</summary>
    public bool WaitlistEnabled { get; set; }

    /// <summary>Gets or sets a value indicating whether a digital QR pass is issued for orders of this product</summary>
    public bool QRCodePassEnabled { get; set; }

    /// <summary>Gets or sets a value indicating whether the cart hold timer is shown and enforced for this product</summary>
    public bool EnableCartHoldTimer { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the product is enabled for booking</summary>
    public bool Enabled { get; set; }
}
