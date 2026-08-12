using System.Text.Json;
using Nop.Core.Domain.Orders;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Orders;
using NopStation.Plugin.Misc.BookingSystem.Domains;
using NopStation.Plugin.Misc.BookingSystem.Models;

namespace NopStation.Plugin.Misc.BookingSystem.Services;

public class BookingOrderFulfillmentService : IBookingOrderFulfillmentService
{
    private readonly IOrderService _orderService;
    private readonly IBookingService _bookingService;
    private readonly ICustomerService _customerService;
    private readonly IGenericAttributeService _genericAttributeService;
    private readonly IQRScanService _qrScanService;
    private readonly IAddressService _addressService;
    private readonly IWhatsAppMessagingService _whatsAppMessagingService;

    public BookingOrderFulfillmentService(
        IOrderService orderService,
        IBookingService bookingService,
        ICustomerService customerService,
        IGenericAttributeService genericAttributeService,
        IQRScanService qrScanService,
        IAddressService addressService,
        IWhatsAppMessagingService whatsAppMessagingService)
    {
        _orderService = orderService;
        _bookingService = bookingService;
        _customerService = customerService;
        _genericAttributeService = genericAttributeService;
        _qrScanService = qrScanService;
        _addressService = addressService;
        _whatsAppMessagingService = whatsAppMessagingService;
    }

    public async Task CreatePendingBookingsAsync(Order order)
    {
        if (order == null)
            return;

        var customer = await _customerService.GetCustomerByIdAsync(order.CustomerId);
        var selectionsJson = customer == null
            ? null
            : await _genericAttributeService.GetAttributeAsync<string>(customer, BookingSystemDefaults.BookingCartSelectionsAttribute, order.StoreId);

        var selections = string.IsNullOrWhiteSpace(selectionsJson)
            ? new List<BookingCartSelection>()
            : JsonSerializer.Deserialize<List<BookingCartSelection>>(selectionsJson) ?? new List<BookingCartSelection>();

        var items = await _orderService.GetOrderItemsAsync(order.Id);
        foreach (var item in items)
        {
            var config = await _bookingService.GetBookingProductConfigByProductIdAsync(item.ProductId);
            if (config == null || !config.Enabled)
                continue;

            if (await _bookingService.GetBookingOrderItemDetailsByOrderItemIdAsync(item.Id) != null)
                continue;

            var selection = selections.FirstOrDefault(s => s.ProductId == item.ProductId);
            var start = item.RentalStartDateUtc ?? selection?.StartDateUtc;
            var end = item.RentalEndDateUtc ?? selection?.EndDateUtc;
            if (!start.HasValue || !end.HasValue)
                continue;

            var mappings = await _bookingService.GetResourceMappingsByConfigIdAsync(config.Id);
            await _bookingService.InsertBookingOrderItemDetailsAsync(new BookingOrderItemDetails
            {
                OrderItemId = item.Id,
                BookingProductConfigId = config.Id,
                ResourceId = mappings.FirstOrDefault()?.ResourceId,
                StartDateTimeUtc = start.Value,
                EndDateTimeUtc = end.Value,
                BookingStatus = BookingStatus.Pending,
                AttendeeDataJson = selection == null
                    ? null
                    : JsonSerializer.Serialize(new
                    {
                        selection.SelectedAddonIds,
                        selection.Quantity,
                        selection.GuestCount
                    })
            });
        }

        if (customer != null)
        {
            await _genericAttributeService.SaveAttributeAsync(customer, BookingSystemDefaults.BookingCartSelectionsAttribute, "[]", order.StoreId);
            await _bookingService.ReleaseCartHoldsForCustomerAsync(customer.Id, order.StoreId);
        }
    }

    public async Task ConfirmPaidBookingsAsync(Order order)
    {
        if (order == null)
            return;

        var items = await _orderService.GetOrderItemsAsync(order.Id);
        foreach (var item in items)
        {
            var config = await _bookingService.GetBookingProductConfigByProductIdAsync(item.ProductId);
            if (config == null || !config.Enabled)
                continue;

            var details = await _bookingService.GetBookingOrderItemDetailsByOrderItemIdAsync(item.Id);
            var newlyConfirmed = false;

            if (details == null)
            {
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
                newlyConfirmed = true;
            }
            else if (details.BookingStatus == BookingStatus.Pending)
            {
                details.BookingStatus = BookingStatus.Confirmed;
                await _bookingService.UpdateBookingOrderItemDetailsAsync(details);
                newlyConfirmed = true;
            }
            else if (details.BookingStatus != BookingStatus.Confirmed)
            {
                continue;
            }

            if (!newlyConfirmed || !config.QRCodePassEnabled)
                continue;

            var pass = await _qrScanService.GeneratePassForOrderAsync(item.Id);
            if (pass == null)
                continue;

            var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
            await _whatsAppMessagingService.SendInstantPassAlertAsync(pass, billingAddress?.PhoneNumber);
        }
    }
}
