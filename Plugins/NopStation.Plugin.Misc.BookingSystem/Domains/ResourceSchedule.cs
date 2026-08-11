using Nop.Core;

namespace NopStation.Plugin.Misc.BookingSystem.Domains;

/// <summary>
/// Represents a working-hours schedule entry for a resource (weekly base schedule, a daily break,
/// or a holiday/exception block)
/// </summary>
public class ResourceSchedule : BaseEntity
{
    /// <summary>Gets or sets the resource identifier this schedule belongs to</summary>
    public int ResourceId { get; set; }

    /// <summary>Gets or sets a value indicating whether this is a working window (true) or a blocked exception/break window (false)</summary>
    public bool IsAvailable { get; set; } = true;

    /// <summary>For a recurring weekly rule, the day of week (0 = Sunday ... 6 = Saturday). Null for one-off date rules.</summary>
    public int? DayOfWeek { get; set; }

    /// <summary>Gets or sets the specific date this schedule applies to (for exceptions). Null for recurring rules.</summary>
    public DateTime? SpecificDateUtc { get; set; }

    /// <summary>Start of window as minutes from midnight (e.g. 540 = 09:00)</summary>
    public int StartMinutes { get; set; }

    /// <summary>End of window as minutes from midnight (e.g. 1080 = 18:00)</summary>
    public int EndMinutes { get; set; }

    /// <summary>Convenience: start time of day</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public TimeSpan StartTime
    {
        get => TimeSpan.FromMinutes(StartMinutes);
        set => StartMinutes = (int)value.TotalMinutes;
    }

    /// <summary>Convenience: end time of day</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public TimeSpan EndTime
    {
        get => TimeSpan.FromMinutes(EndMinutes);
        set => EndMinutes = (int)value.TotalMinutes;
    }
}
