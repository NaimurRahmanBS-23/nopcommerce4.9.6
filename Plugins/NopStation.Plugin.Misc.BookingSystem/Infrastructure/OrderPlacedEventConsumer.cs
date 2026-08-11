using System.Text.Json;
using Nop.Core.Domain.Orders;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Events;
using Nop.Services.Orders;
using NopStation.Plugin.Misc.BookingSystem.Domains;
using NopStation.Plugin.Misc.BookingSystem.Models;
using NopStation.Plugin.Misc.BookingSystem.Services;

namespace NopStation.Plugin.Misc.BookingSystem.Infrastructure;

/// <summary>
/// Creates booking order-item details when an order is placed from cart booking selections
/// </summary>
public class OrderPlacedEventConsumer : IConsumer<OrderPlacedEvent>
{
    private readonly IOrderService _orderService;
    private readonly IBookingService _bookingService;
    private readonly ICustomerService _customerService;
    private readonly IGenericAttributeService _genericAttributeService;

    public OrderPlacedEventConsumer(
        IOrderService orderService,
        IBookingService bookingService,
        ICustomerService customerService,
        IGenericAttributeService genericAttributeService)
    {
        _orderService = orderService;
        _bookingService = bookingService;
        _customerService = customerService;
        _genericAttributeService = genericAttributeService;
    }

    public async Task HandleEventAsync(OrderPlacedEvent eventMessage)
    {
        if (eventMessage?.Order == null)
            return;

        var customer = await _customerService.GetCustomerByIdAsync(eventMessage.Order.CustomerId);
        var selectionsJson = customer == null
            ? null
            : await _genericAttributeService.GetAttributeAsync<string>(customer, BookingSystemDefaults.BookingCartSelectionsAttribute, eventMessage.Order.StoreId);

        var selections = string.IsNullOrWhiteSpace(selectionsJson)
            ? new List<BookingCartSelection>()
            : JsonSerializer.Deserialize<List<BookingCartSelection>>(selectionsJson) ?? new List<BookingCartSelection>();

        var items = await _orderService.GetOrderItemsAsync(eventMessage.Order.Id);
        foreach (var item in items)
        {
            var config = await _bookingService.GetBookingProductConfigByProductIdAsync(item.ProductId);
            if (config == null || !config.Enabled)
                continue;

            var existing = await _bookingService.GetBookingOrderItemDetailsByOrderItemIdAsync(item.Id);
            if (existing != null)
                continue;

            var selection = selections.FirstOrDefault(s => s.ProductId == item.ProductId);
            var start = item.RentalStartDateUtc ?? selection?.StartDateUtc;
            var end = item.RentalEndDateUtc ?? selection?.EndDateUtc;
            if (!start.HasValue || !end.HasValue)
                continue;

            var mappings = await _bookingService.GetResourceMappingsByConfigIdAsync(config.Id);
            var resourceId = mappings.FirstOrDefault()?.ResourceId;

            await _bookingService.InsertBookingOrderItemDetailsAsync(new BookingOrderItemDetails
            {
                OrderItemId = item.Id,
                BookingProductConfigId = config.Id,
                ResourceId = resourceId,
                StartDateTimeUtc = start.Value,
                EndDateTimeUtc = end.Value,
                BookingStatus = BookingStatus.Pending,
                AttendeeDataJson = selection == null
                    ? null
                    : JsonSerializer.Serialize(new { selection.SelectedAddonIds })
            });
        }

        if (customer != null)
            await _genericAttributeService.SaveAttributeAsync(customer, BookingSystemDefaults.BookingCartSelectionsAttribute, "[]", eventMessage.Order.StoreId);
    }
}
