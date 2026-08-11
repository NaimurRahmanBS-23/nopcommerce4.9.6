using Nop.Core.Domain.Orders;
using Nop.Services.Common;
using Nop.Services.Events;
using Nop.Services.Orders;
using NopStation.Plugin.Misc.BookingSystem.Domains;
using NopStation.Plugin.Misc.BookingSystem.Services;

namespace NopStation.Plugin.Misc.BookingSystem.Infrastructure;

/// <summary>
/// Event consumer for OrderPaidEvent & OrderStatusChangedEvent
/// </summary>
public class OrderPaidEventConsumer : IConsumer<OrderPaidEvent>, IConsumer<OrderStatusChangedEvent>
{
    private readonly IOrderService _orderService;
    private readonly IAddressService _addressService;
    private readonly IBookingService _bookingService;
    private readonly IQRScanService _qrScanService;
    private readonly IWhatsAppMessagingService _whatsAppMessagingService;
    private readonly IWaitlistService _waitlistService;

    public OrderPaidEventConsumer(
        IOrderService orderService,
        IAddressService addressService,
        IBookingService bookingService,
        IQRScanService qrScanService,
        IWhatsAppMessagingService whatsAppMessagingService,
        IWaitlistService waitlistService)
    {
        _orderService = orderService;
        _addressService = addressService;
        _bookingService = bookingService;
        _qrScanService = qrScanService;
        _whatsAppMessagingService = whatsAppMessagingService;
        _waitlistService = waitlistService;
    }

    public async Task HandleEventAsync(OrderPaidEvent eventMessage)
    {
        if (eventMessage?.Order == null)
            return;

        var items = await _orderService.GetOrderItemsAsync(eventMessage.Order.Id);
        foreach (var item in items)
        {
            var config = await _bookingService.GetBookingProductConfigByProductIdAsync(item.ProductId);
            if (config == null || !config.Enabled)
                continue;

            var details = await _bookingService.GetBookingOrderItemDetailsByOrderItemIdAsync(item.Id);
            if (details == null)
            {
                // Fallback: create from rental dates on the order item
                if (!item.RentalStartDateUtc.HasValue || !item.RentalEndDateUtc.HasValue)
                    continue;

                var mappings = await _bookingService.GetResourceMappingsByConfigIdAsync(config.Id);
                details = new BookingOrderItemDetails
                {
                    OrderItemId = item.Id,
                    BookingProductConfigId = config.Id,
                    ResourceId = mappings.FirstOrDefault()?.ResourceId,
                    StartDateTimeUtc = item.RentalStartDateUtc.Value,
                    EndDateTimeUtc = item.RentalEndDateUtc.Value,
                    BookingStatus = BookingStatus.Confirmed
                };
                await _bookingService.InsertBookingOrderItemDetailsAsync(details);
            }
            else
            {
                details.BookingStatus = BookingStatus.Confirmed;
                await _bookingService.UpdateBookingOrderItemDetailsAsync(details);
            }

            if (config.QRCodePassEnabled)
            {
                var pass = await _qrScanService.GeneratePassForOrderAsync(item.Id);
                if (pass != null)
                {
                    var billingAddress = await _addressService.GetAddressByIdAsync(eventMessage.Order.BillingAddressId);
                    await _whatsAppMessagingService.SendInstantPassAlertAsync(pass, billingAddress?.PhoneNumber);
                }
            }
        }
    }

    public async Task HandleEventAsync(OrderStatusChangedEvent eventMessage)
    {
        if (eventMessage?.Order == null || eventMessage.Order.OrderStatus != OrderStatus.Cancelled)
            return;

        var items = await _orderService.GetOrderItemsAsync(eventMessage.Order.Id);
        foreach (var item in items)
        {
            var details = await _bookingService.GetBookingOrderItemDetailsByOrderItemIdAsync(item.Id);
            if (details != null)
            {
                details.BookingStatus = BookingStatus.Cancelled;
                await _bookingService.UpdateBookingOrderItemDetailsAsync(details);

                // Auto promote waitlist
                await _waitlistService.ProcessAutoPromotionOnCancellationAsync(details.BookingProductConfigId, details.StartDateTimeUtc);
            }
        }
    }
}
