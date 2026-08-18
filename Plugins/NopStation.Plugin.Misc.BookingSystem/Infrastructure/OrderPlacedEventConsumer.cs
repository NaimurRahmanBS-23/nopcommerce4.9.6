using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Services.Events;
using NopStation.Plugin.Misc.BookingSystem.Services;

namespace NopStation.Plugin.Misc.BookingSystem.Infrastructure;

/// <summary>
/// Holds the slot when the order is placed. The seat is confirmed only after payment
/// (OrderPaidEvent), including $0 carts that nopCommerce already marks as paid.
/// Offline methods such as Check / Money Order stay Pending until an admin marks them paid.
/// </summary>
public class OrderPlacedEventConsumer : IConsumer<OrderPlacedEvent>
{
    private readonly IBookingOrderFulfillmentService _fulfillmentService;

    public OrderPlacedEventConsumer(IBookingOrderFulfillmentService fulfillmentService)
    {
        _fulfillmentService = fulfillmentService;
    }

    public async Task HandleEventAsync(OrderPlacedEvent eventMessage)
    {
        var order = eventMessage?.Order;
        if (order == null)
            return;

        await _fulfillmentService.CreatePendingBookingsAsync(order);

        if (order.PaymentStatus == PaymentStatus.Paid)
            await _fulfillmentService.ConfirmPaidBookingsAsync(order);
    }
}
