using Nop.Core;

namespace NopStation.Plugin.Misc.BookingSystem.Domains;

/// <summary>
/// Maps a booking product configuration to the resources that can fulfil it (many-to-many)
/// </summary>
public class BookingResourceMapping : BaseEntity
{
    /// <summary>Gets or sets the booking product configuration identifier</summary>
    public int BookingProductConfigId { get; set; }

    /// <summary>Gets or sets the resource identifier</summary>
    public int ResourceId { get; set; }
}
