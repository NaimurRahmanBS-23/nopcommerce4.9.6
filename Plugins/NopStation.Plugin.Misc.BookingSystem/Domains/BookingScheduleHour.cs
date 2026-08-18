using Nop.Core;

namespace NopStation.Plugin.Misc.BookingSystem.Domains;

/// <summary>
/// One weekday window for a product config or a schedule shortcut.
/// </summary>
public class BookingScheduleHour : BaseEntity
{
    public int OwnerTypeId { get; set; }

    public int OwnerId { get; set; }

    public ScheduleHourOwnerType OwnerType
    {
        get => (ScheduleHourOwnerType)OwnerTypeId;
        set => OwnerTypeId = (int)value;
    }

    public bool IsAvailable { get; set; } = true;

    public int DayOfWeek { get; set; }

    public int StartMinutes { get; set; }

    public int EndMinutes { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public TimeSpan StartTime
    {
        get => TimeSpan.FromMinutes(StartMinutes);
        set => StartMinutes = (int)value.TotalMinutes;
    }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public TimeSpan EndTime
    {
        get => TimeSpan.FromMinutes(EndMinutes);
        set => EndMinutes = (int)value.TotalMinutes;
    }
}
