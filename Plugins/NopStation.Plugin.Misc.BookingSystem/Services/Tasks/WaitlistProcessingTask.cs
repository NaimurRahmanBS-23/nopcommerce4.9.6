using Nop.Services.ScheduleTasks;

namespace NopStation.Plugin.Misc.BookingSystem.Services.Tasks;

/// <summary>
/// Scheduled task to process waitlist offer timeouts and auto-promote queue members
/// </summary>
public class WaitlistProcessingTask : IScheduleTask
{
    private readonly IWaitlistService _waitlistService;

    public WaitlistProcessingTask(IWaitlistService waitlistService)
    {
        _waitlistService = waitlistService;
    }

    public async Task ExecuteAsync()
    {
        await _waitlistService.ProcessExpiredWaitlistOffersAsync();
    }
}
