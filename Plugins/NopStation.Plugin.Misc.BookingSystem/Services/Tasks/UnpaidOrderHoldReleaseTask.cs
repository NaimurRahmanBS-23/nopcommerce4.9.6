using Nop.Core.Domain.Payments;
using Nop.Data;
using Nop.Services.Orders;
using Nop.Services.ScheduleTasks;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Services.Tasks;

/// <summary>
/// Releases unpaid holds, and confirms any paid orders that missed the OrderPaid event.
/// </summary>
public class UnpaidOrderHoldReleaseTask : IScheduleTask
{
    private readonly IRepository<BookingOrderItemDetails> _orderItemDetailsRepository;
    private readonly BookingSystemSettings _settings;
    private readonly IWaitlistService _waitlistService;
    private readonly IOrderService _orderService;
    private readonly IBookingOrderFulfillmentService _fulfillmentService;
    private readonly IBookingService _bookingService;

    public UnpaidOrderHoldReleaseTask(
        IRepository<BookingOrderItemDetails> orderItemDetailsRepository,
        BookingSystemSettings settings,
        IWaitlistService waitlistService,
        IOrderService orderService,
        IBookingOrderFulfillmentService fulfillmentService,
        IBookingService bookingService)
    {
        _orderItemDetailsRepository = orderItemDetailsRepository;
        _settings = settings;
        _waitlistService = waitlistService;
        _orderService = orderService;
        _fulfillmentService = fulfillmentService;
        _bookingService = bookingService;
    }

    public async Task ExecuteAsync()
    {
        await _bookingService.ReleaseExpiredCartHoldsAsync();

        var holdMinutes = _settings.UnpaidOrderHoldMinutes > 0 ? _settings.UnpaidOrderHoldMinutes : 30;
        var cutoff = DateTime.UtcNow.AddMinutes(-holdMinutes);

        var pending = await _orderItemDetailsRepository.Table
            .Where(b => b.BookingStatusId == (int)BookingStatus.Pending)
            .ToListAsync();

        foreach (var booking in pending)
        {
            var orderItem = await _orderService.GetOrderItemByIdAsync(booking.OrderItemId);
            var order = orderItem != null ? await _orderService.GetOrderByIdAsync(orderItem.OrderId) : null;

            if (order != null && order.PaymentStatus == PaymentStatus.Paid)
            {
                await _fulfillmentService.ConfirmPaidBookingsAsync(order);
                continue;
            }

            if (order != null && order.CreatedOnUtc > cutoff)
                continue;

            booking.BookingStatus = BookingStatus.Cancelled;
            await _orderItemDetailsRepository.UpdateAsync(booking);
            await _waitlistService.ProcessAutoPromotionOnCancellationAsync(booking.BookingProductConfigId, booking.StartDateTimeUtc);
        }
    }
}
