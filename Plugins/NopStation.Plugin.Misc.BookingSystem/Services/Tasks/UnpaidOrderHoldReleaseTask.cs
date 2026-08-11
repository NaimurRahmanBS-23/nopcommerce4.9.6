using Nop.Data;
using Nop.Services.ScheduleTasks;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Services.Tasks;

/// <summary>
/// Scheduled task to release held booking slots when pending orders remain unpaid past threshold
/// </summary>
public class UnpaidOrderHoldReleaseTask : IScheduleTask
{
    private readonly IRepository<BookingOrderItemDetails> _orderItemDetailsRepository;
    private readonly BookingSystemSettings _settings;
    private readonly IWaitlistService _waitlistService;

    public UnpaidOrderHoldReleaseTask(
        IRepository<BookingOrderItemDetails> orderItemDetailsRepository,
        BookingSystemSettings settings,
        IWaitlistService waitlistService)
    {
        _orderItemDetailsRepository = orderItemDetailsRepository;
        _settings = settings;
        _waitlistService = waitlistService;
    }

    public async Task ExecuteAsync()
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-_settings.UnpaidOrderHoldMinutes);

        var staleHoldBookings = await _orderItemDetailsRepository.Table
            .Where(b => b.BookingStatusId == (int)BookingStatus.Pending
                     && b.StartDateTimeUtc <= cutoff)
            .ToListAsync();

        foreach (var booking in staleHoldBookings)
        {
            booking.BookingStatus = BookingStatus.Cancelled;
            await _orderItemDetailsRepository.UpdateAsync(booking);

            // Auto promote waitlisted customer if slot freed
            await _waitlistService.ProcessAutoPromotionOnCancellationAsync(booking.BookingProductConfigId, booking.StartDateTimeUtc);
        }
    }
}
