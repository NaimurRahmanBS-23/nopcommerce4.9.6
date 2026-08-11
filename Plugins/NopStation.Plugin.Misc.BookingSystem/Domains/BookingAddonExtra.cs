using Nop.Core;

namespace NopStation.Plugin.Misc.BookingSystem.Domains;

/// <summary>
/// Represents the billing type for an add-on extra option
/// </summary>
public enum AddonBillingType
{
    /// <summary>Flat price per booking (e.g. Damage Waiver Insurance +$15)</summary>
    PerBooking = 1,

    /// <summary>Price per person / quantity (e.g. Breakfast Buffet +$20/person)</summary>
    PerPerson = 2,

    /// <summary>Price per day / duration (e.g. Child Safety Seat +$10/day)</summary>
    PerDay = 3
}

/// <summary>
/// Represents an optional add-on extra product or service (helmet, insurance, etc.) attached to a booking product
/// </summary>
public class BookingAddonExtra : BaseEntity
{
    /// <summary>Gets or sets the booking product configuration identifier</summary>
    public int BookingProductConfigId { get; set; }

    /// <summary>Gets or sets the add-on name</summary>
    public string Name { get; set; }

    /// <summary>Gets or sets the price of the add-on extra</summary>
    public decimal Price { get; set; }

    /// <summary>Gets or sets the billing type identifier</summary>
    public int BillingTypeId { get; set; }

    /// <summary>Gets or sets the billing type</summary>
    public AddonBillingType BillingType
    {
        get => (AddonBillingType)BillingTypeId;
        set => BillingTypeId = (int)value;
    }

    /// <summary>Gets or sets a value indicating whether this add-on extra is mandatory</summary>
    public bool IsRequired { get; set; }

    /// <summary>Gets or sets the display order</summary>
    public int DisplayOrder { get; set; }
}
