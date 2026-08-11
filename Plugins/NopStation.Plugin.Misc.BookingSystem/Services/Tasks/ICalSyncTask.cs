using Nop.Services.ScheduleTasks;

namespace NopStation.Plugin.Misc.BookingSystem.Services.Tasks;

/// <summary>
/// Scheduled task to execute 2-way iCal sync
/// </summary>
public class ICalSyncTask : IScheduleTask
{
    private readonly ICalendarSyncService _calendarSyncService;
    private readonly IBookingService _bookingService;

    public ICalSyncTask(ICalendarSyncService calendarSyncService, IBookingService bookingService)
    {
        _calendarSyncService = calendarSyncService;
        _bookingService = bookingService;
    }

    public async Task ExecuteAsync()
    {
        var resources = await _bookingService.GetAllResourcesAsync();
        foreach (var resource in resources)
        {
            if (!string.IsNullOrWhiteSpace(resource.ExternalICalUrl))
            {
                await _calendarSyncService.ImportExternalICalFeedAsync(resource.Id, resource.ExternalICalUrl);
            }
        }
    }
}
