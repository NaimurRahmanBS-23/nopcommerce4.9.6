namespace NopStation.Plugin.Misc.BookingSystem.Domains;

/// <summary>
/// Owner of a weekly hours row: a bookable product, or a reusable schedule shortcut.
/// </summary>
public enum ScheduleHourOwnerType
{
    ProductConfig = 1,
    Preset = 2
}
