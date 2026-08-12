using Nop.Core.Domain.Orders;
using Nop.Services.Events;
using Nop.Services.Orders;
using NopStation.Plugin.Misc.BookingSystem.Domains;
using NopStation.Plugin.Misc.BookingSystem.Services;

namespace NopStation.Plugin.Misc.BookingSystem.Infrastructure;

/// <summary>
/// Confirms the booking (reserves the seat) only after the order is paid.
/// </summary>
public class OrderPaidEventConsumer : IConsumer<OrderPaidEvent>, IConsumer<OrderStatusChangedEvent>
{
    private readonly IOrderService _orderService;
    private readonly IBookingService _bookingService;
    private readonly IWaitlistService _waitlistService;
    private readonly IBookingOrderFulfillmentService _fulfillmentService;

    public OrderPaidEventConsumer(
        IOrderService orderService,
        IBookingService bookingService,
        IWaitlistService waitlistService,
        IBookingOrderFulfillmentService fulfillmentService)
    {
        _orderService = orderService;
        _bookingService = bookingService;
        _waitlistService = waitlistService;
        _fulfillmentService = fulfillmentService;
    }

    public async Task HandleEventAsync(OrderPaidEvent eventMessage)
    {
        if (eventMessage?.Order == null)
            return;

        await _fulfillmentService.ConfirmPaidBookingsAsync(eventMessage.Order);
    }

    public async Task HandleEventAsync(OrderStatusChangedEvent eventMessage)
    {
        if (eventMessage?.Order == null || eventMessage.Order.OrderStatus != OrderStatus.Cancelled)
            return;

        var items = await _orderService.GetOrderItemsAsync(eventMessage.Order.Id);
        foreach (var item in items)
        {
            var details = await _bookingService.GetBookingOrderItemDetailsByOrderItemIdAsync(item.Id);
            if (details == null)
                continue;

            details.BookingStatus = BookingStatus.Cancelled;
            await _bookingService.UpdateBookingOrderItemDetailsAsync(details);
            await _waitlistService.ProcessAutoPromotionOnCancellationAsync(details.BookingProductConfigId, details.StartDateTimeUtc);
        }
    }
}
