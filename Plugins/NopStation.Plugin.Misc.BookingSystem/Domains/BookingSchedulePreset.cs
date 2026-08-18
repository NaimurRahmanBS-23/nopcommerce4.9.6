using Nop.Core;

namespace NopStation.Plugin.Misc.BookingSystem.Domains;

/// <summary>
/// Named weekly-hours shortcut that can be copied onto any bookable product.
/// </summary>
public class BookingSchedulePreset : BaseEntity
{
    public string Name { get; set; }

    public int DisplayOrder { get; set; }
}
