using Nop.Core;

namespace NopStation.Plugin.Misc.BookingSystem.Domains;

/// <summary>
/// Represents a bookable resource: physical equipment, a space, or a staff member
/// </summary>
public class BookingResource : BaseEntity
{
    /// <summary>Gets or sets the resource name (e.g. "E-Bike Alpha", "Room 101", "Dr. Smith")</summary>
    public string Name { get; set; }

    /// <summary>Gets or sets the resource type identifier</summary>
    public int ResourceTypeId { get; set; }

    /// <summary>Gets or sets the resource type</summary>
    public ResourceType ResourceType
    {
        get => (ResourceType)ResourceTypeId;
        set => ResourceTypeId = (int)value;
    }

    /// <summary>Gets or sets the quantity/capacity of this resource available. Defaults to 1.</summary>
    public int Quantity { get; set; } = 1;

    /// <summary>UI alias for Quantity (not a separate DB column)</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public int Capacity { get => Quantity; set => Quantity = value; }

    /// <summary>Gets or sets external iCal feed URL for 2-way sync</summary>
    public string ExternalICalUrl { get; set; }

    /// <summary>Gets or sets an optional SKU / identifier used at the point of scan</summary>
    public string Sku { get; set; }

    /// <summary>Gets or sets the default pickup / check-in location displayed on the pass</summary>
    public string Location { get; set; }

    /// <summary>Gets or sets a value indicating whether the resource is active</summary>
    public bool Active { get; set; } = true;
}
