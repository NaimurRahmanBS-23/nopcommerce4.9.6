using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Services.Events;
using Nop.Services.Orders;
using NopStation.Plugin.Misc.BookingSystem.Services;

namespace NopStation.Plugin.Misc.BookingSystem.Infrastructure;

/// <summary>
/// Holds the slot on order place, then marks offline/$0 booking orders paid so the seat is confirmed.
/// </summary>
public class OrderPlacedEventConsumer : IConsumer<OrderPlacedEvent>
{
    private static readonly string[] OfflinePaymentMethods =
    [
        "Payments.CheckMoneyOrder",
        "Payments.Manual",
        "Payments.PurchaseOrder"
    ];

    private readonly IBookingOrderFulfillmentService _fulfillmentService;
    private readonly IOrderProcessingService _orderProcessingService;
    private readonly IOrderService _orderService;
    private readonly IBookingService _bookingService;

    public OrderPlacedEventConsumer(
        IBookingOrderFulfillmentService fulfillmentService,
        IOrderProcessingService orderProcessingService,
        IOrderService orderService,
        IBookingService bookingService)
    {
        _fulfillmentService = fulfillmentService;
        _orderProcessingService = orderProcessingService;
        _orderService = orderService;
        _bookingService = bookingService;
    }

    public async Task HandleEventAsync(OrderPlacedEvent eventMessage)
    {
        var order = eventMessage?.Order;
        if (order == null)
            return;

        await _fulfillmentService.CreatePendingBookingsAsync(order);

        if (order.PaymentStatus == PaymentStatus.Paid)
        {
            await _fulfillmentService.ConfirmPaidBookingsAsync(order);
            return;
        }

        if (!_orderProcessingService.CanMarkOrderAsPaid(order))
            return;

        if (!await OrderHasBookableItemsAsync(order))
            return;

        if (!ShouldAutoMarkPaid(order))
            return;

        // Check/Money Order and $0 carts never hit a gateway, so mark paid here.
        // OrderPaidEvent then confirms the booking and reserves the seat.
        await _orderProcessingService.MarkOrderAsPaidAsync(order);
    }

    private static bool ShouldAutoMarkPaid(Order order)
    {
        if (order.OrderTotal == decimal.Zero)
            return true;

        var method = order.PaymentMethodSystemName ?? string.Empty;
        return OfflinePaymentMethods.Any(m => method.Equals(m, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<bool> OrderHasBookableItemsAsync(Order order)
    {
        var items = await _orderService.GetOrderItemsAsync(order.Id);
        foreach (var item in items)
        {
            var config = await _bookingService.GetBookingProductConfigByProductIdAsync(item.ProductId);
            if (config is { Enabled: true })
                return true;
        }

        return false;
    }
}
