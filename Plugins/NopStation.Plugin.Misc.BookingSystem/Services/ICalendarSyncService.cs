namespace NopStation.Plugin.Misc.BookingSystem.Services;

/// <summary>
/// Service interface for 2-way iCal (.ics) calendar sync
/// </summary>
public interface ICalendarSyncService
{
    /// <summary>
    /// Generates an iCal (.ics) calendar feed for a given resource or product configuration
    /// </summary>
    Task<string> GenerateICalFeedAsync(int? resourceId = null, int? configId = null);

    /// <summary>
    /// Imports external iCal feeds (e.g. Airbnb, Booking.com, Google Calendar) to sync external reservations
    /// </summary>
    Task ImportExternalICalFeedAsync(int resourceId, string iCalUrl);
}
