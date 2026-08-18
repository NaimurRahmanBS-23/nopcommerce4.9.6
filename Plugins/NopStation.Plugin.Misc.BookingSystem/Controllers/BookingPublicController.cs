using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Services.Seo;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;
using NopStation.Plugin.Misc.BookingSystem.Domains;
using NopStation.Plugin.Misc.BookingSystem.Models;
using NopStation.Plugin.Misc.BookingSystem.Services;

namespace NopStation.Plugin.Misc.BookingSystem.Controllers;

public class BookingPublicController : BasePluginController
{
    #region Fields

    private readonly IBookingService _bookingService;
    private readonly IWaitlistService _waitlistService;
    private readonly IQRScanService _qrScanService;
    private readonly IWorkContext _workContext;
    private readonly IStoreContext _storeContext;
    private readonly IProductService _productService;
    private readonly ILocalizationService _localizationService;
    private readonly ICustomerService _customerService;
    private readonly IShoppingCartService _shoppingCartService;
    private readonly IGenericAttributeService _genericAttributeService;
    private readonly IOrderService _orderService;
    private readonly IUrlRecordService _urlRecordService;
    private readonly IDateTimeHelper _dateTimeHelper;
    private readonly BookingSystemSettings _settings;

    #endregion

    #region Ctor

    public BookingPublicController(
        IBookingService bookingService,
        IWaitlistService waitlistService,
        IQRScanService qrScanService,
        IWorkContext workContext,
        IStoreContext storeContext,
        IProductService productService,
        ILocalizationService localizationService,
        ICustomerService customerService,
        IShoppingCartService shoppingCartService,
        IGenericAttributeService genericAttributeService,
        IOrderService orderService,
        IUrlRecordService urlRecordService,
        IDateTimeHelper dateTimeHelper,
        BookingSystemSettings settings)
    {
        _bookingService = bookingService;
        _waitlistService = waitlistService;
        _qrScanService = qrScanService;
        _workContext = workContext;
        _storeContext = storeContext;
        _productService = productService;
        _localizationService = localizationService;
        _customerService = customerService;
        _shoppingCartService = shoppingCartService;
        _genericAttributeService = genericAttributeService;
        _orderService = orderService;
        _urlRecordService = urlRecordService;
        _dateTimeHelper = dateTimeHelper;
        _settings = settings;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// Slot picker values are UTC with a trailing 'Z'. Date-only and datetime-local
    /// values from the widget/reschedule form are store/user wall-clock times.
    /// </summary>
    private async Task<DateTime?> TryParseBookingDateUtcAsync(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        if (!DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt) &&
            !DateTime.TryParse(value, out dt))
            return null;

        if (dt.Kind == DateTimeKind.Utc)
            return dt;
        if (dt.Kind == DateTimeKind.Local)
            return dt.ToUniversalTime();

        var timeZone = await _dateTimeHelper.GetCurrentTimeZoneAsync();
        return _dateTimeHelper.ConvertToUtcTime(DateTime.SpecifyKind(dt, DateTimeKind.Unspecified), timeZone);
    }

    private static string ToUtcIso(DateTime utc)
    {
        return DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToString("yyyy-MM-ddTHH:mm:ssZ");
    }

    private DateTime ToStoreUtcRangeStart(DateTime date)
    {
        var local = DateTime.SpecifyKind(date.Date, DateTimeKind.Unspecified);
        return _dateTimeHelper.ConvertToUtcTime(local, _dateTimeHelper.DefaultStoreTimeZone);
    }

    #endregion

    #region Methods

    [HttpGet]
    public async Task<IActionResult> GetAvailability(int productId, DateTime startDate, DateTime endDate, int durationMinutes = 0)
    {
        // Date-only values from the widget are store-local calendar days (09:00 means 9am at the store, not UTC).
        DateTime startUtc;
        DateTime endUtc;
        if (startDate.TimeOfDay == TimeSpan.Zero && endDate.TimeOfDay == TimeSpan.Zero)
        {
            startUtc = ToStoreUtcRangeStart(startDate);
            endUtc = ToStoreUtcRangeStart(endDate);
            if (endUtc <= startUtc)
                endUtc = startUtc.AddDays(1);
        }
        else
        {
            startUtc = startDate.Kind == DateTimeKind.Local
                ? startDate.ToUniversalTime()
                : _dateTimeHelper.ConvertToUtcTime(DateTime.SpecifyKind(startDate, DateTimeKind.Unspecified), _dateTimeHelper.DefaultStoreTimeZone);
            endUtc = endDate.Kind == DateTimeKind.Local
                ? endDate.ToUniversalTime()
                : _dateTimeHelper.ConvertToUtcTime(DateTime.SpecifyKind(endDate, DateTimeKind.Unspecified), _dateTimeHelper.DefaultStoreTimeZone);
        }

        var customer = await _workContext.GetCurrentCustomerAsync();
        var config = await _bookingService.GetBookingProductConfigByProductIdAsync(productId);
        var slotLength = config?.SlotLengthMinutes > 0 ? config.SlotLengthMinutes : 1440;
        if (durationMinutes <= 0)
            durationMinutes = Math.Max(slotLength, config?.MinDuration > 0 ? config.MinDuration * 60 : slotLength);

        var showBooked = _settings.ShowBookedTimeSlots;
        var timedSlots = config?.SlotLengthMinutes > 0
            ? await _bookingService.GetTimedSlotsAsync(productId, startUtc, endUtc, customer?.Id, durationMinutes)
            : new List<BookingSlotInfo>();

        object slots;
        if (timedSlots.Count > 0)
        {
            var timed = new List<object>();
            foreach (var s in timedSlots.Where(s => showBooked || s.IsAvailable))
            {
                var userStart = await _dateTimeHelper.ConvertToUserTimeAsync(s.StartUtc, DateTimeKind.Utc);
                var userEnd = await _dateTimeHelper.ConvertToUserTimeAsync(s.EndUtc, DateTimeKind.Utc);
                timed.Add(new
                {
                    value = ToUtcIso(s.StartUtc),
                    label = userStart.ToString("h:mm tt"),
                    endValue = ToUtcIso(s.EndUtc),
                    endLabel = userEnd.ToString("h:mm tt"),
                    remaining = s.Remaining,
                    capacity = s.Capacity,
                    bookedQuantity = s.BookedQuantity,
                    booked = !s.IsAvailable
                });
            }
            slots = timed;
        }
        else
        {
            var days = new List<object>();
            foreach (var s in await _bookingService.GetAvailableSlotsAsync(productId, startUtc, endUtc, customer?.Id, durationMinutes))
            {
                var userStart = await _dateTimeHelper.ConvertToUserTimeAsync(s, DateTimeKind.Utc);
                var userEnd = await _dateTimeHelper.ConvertToUserTimeAsync(s.AddMinutes(durationMinutes), DateTimeKind.Utc);
                days.Add(new
                {
                    value = ToUtcIso(s),
                    label = userStart.ToString("ddd, MMM d"),
                    endValue = ToUtcIso(s.AddMinutes(durationMinutes)),
                    endLabel = userEnd.ToString("ddd, MMM d"),
                    remaining = 1,
                    capacity = 1,
                    bookedQuantity = 0,
                    booked = false
                });
            }
            slots = days;
        }

        return Json(new
        {
            success = true,
            usesTimeSlots = config?.SlotLengthMinutes > 0,
            slotLengthMinutes = slotLength,
            durationMinutes,
            showBookedTimeSlots = showBooked,
            slots
        });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> CalculatePrice([FromBody] BookingPriceCalculationRequestModel request)
    {
        if (request == null || request.ProductId == 0 || string.IsNullOrWhiteSpace(request.StartDate) || string.IsNullOrWhiteSpace(request.EndDate))
            return Json(new { success = false, message = "Invalid parameters." });

        var startUtc = await TryParseBookingDateUtcAsync(request.StartDate);
        var endUtc = await TryParseBookingDateUtcAsync(request.EndDate);
        if (!startUtc.HasValue || !endUtc.HasValue)
            return Json(new { success = false, message = "Invalid date format." });

        if (request.Quantity < 1)
            return Json(new { success = false, message = "Quantity must be at least 1." });

        var config = await _bookingService.GetBookingProductConfigByProductIdAsync(request.ProductId);
        var quantity = request.Quantity;
        if (config?.AvailableQuantity > 0 && quantity > config.AvailableQuantity)
            return Json(new { success = false, message = "Requested quantity is more than available." });

        var price = await _bookingService.CalculateBookingPriceAsync(
            request.ProductId,
            startUtc.Value,
            endUtc.Value,
            request.SelectedAddonIds,
            quantity);

        return Json(new BookingPriceCalculationResultModel
        {
            Success = true,
            TotalPrice = price,
            FormattedTotalPrice = $"${price:F2}"
        });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> AddToCart([FromBody] BookingAddToCartRequestModel request)
    {
        if (request == null || request.ProductId <= 0 ||
            string.IsNullOrWhiteSpace(request.StartDate) || string.IsNullOrWhiteSpace(request.EndDate))
            return Json(new { success = false, message = "Please select start and end date/time." });

        var parsedStart = await TryParseBookingDateUtcAsync(request.StartDate);
        var parsedEnd = await TryParseBookingDateUtcAsync(request.EndDate);
        if (!parsedStart.HasValue || !parsedEnd.HasValue)
            return Json(new { success = false, message = "Invalid date format." });

        var startUtc = parsedStart.Value;
        var endUtc = parsedEnd.Value;
        if (endUtc <= startUtc)
            return Json(new { success = false, message = "End must be after start." });

        var product = await _productService.GetProductByIdAsync(request.ProductId);
        if (product == null || product.Deleted || !product.Published)
            return Json(new { success = false, message = "Product not found." });

        var config = await _bookingService.GetBookingProductConfigByProductIdAsync(product.Id);
        if (config == null || !config.Enabled)
            return Json(new { success = false, message = "This product is not bookable." });

        var quantity = request.Quantity;
        if (quantity < 1)
            return Json(new { success = false, message = "Quantity must be at least 1." });
        var customerForHold = await _workContext.GetCurrentCustomerAsync();
        if (!await _bookingService.IsSlotAvailableAsync(product.Id, startUtc, endUtc, quantity, customerForHold?.Id))
            return Json(new { success = false, message = "Selected slot is not available." });

        if (config.BookingType == BookingType.Event)
        {
            var ticketCap = Math.Max(quantity, config.AvailableQuantity > 0 ? config.AvailableQuantity : 1);
            if (product.OrderMaximumQuantity < ticketCap)
            {
                product.OrderMaximumQuantity = ticketCap;
                await _productService.UpdateProductAsync(product);
            }
        }

        if (!product.IsRental)
        {
            product.IsRental = true;
            await _productService.UpdateProductAsync(product);
        }

        // Pass UTC wall-clock as Unspecified so values match the slot picker (availability is UTC-based)
        var rentalStart = DateTime.SpecifyKind(startUtc, DateTimeKind.Unspecified);
        var rentalEnd = DateTime.SpecifyKind(endUtc, DateTimeKind.Unspecified);

        var customer = customerForHold ?? await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();

        // Replace any previous/expired cart lines for this product so Book again does not leave leftovers.
        var existingLines = (await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id))
            .Where(i => i.ProductId == product.Id)
            .ToList();
        foreach (var oldItem in existingLines)
            await _shoppingCartService.DeleteShoppingCartItemAsync(oldItem);

        var addonIds = request.SelectedAddonIds ?? new List<int>();
        var totalPrice = await _bookingService.CalculateBookingPriceAsync(
            product.Id, startUtc, endUtc, addonIds, quantity);
        var unitPrice = Math.Round(totalPrice / Math.Max(1, quantity), 2);

        if (!product.CustomerEntersPrice
            || product.MinimumCustomerEnteredPrice > unitPrice
            || product.MaximumCustomerEnteredPrice < unitPrice)
        {
            product.CustomerEntersPrice = true;
            product.MinimumCustomerEnteredPrice = decimal.Zero;
            product.MaximumCustomerEnteredPrice = Math.Max(product.MaximumCustomerEnteredPrice, Math.Max(unitPrice, 1_000_000m));
            await _productService.UpdateProductAsync(product);
        }

        var warnings = await _shoppingCartService.AddToCartAsync(
            customer,
            product,
            ShoppingCartType.ShoppingCart,
            store.Id,
            attributesXml: null,
            customerEnteredPrice: unitPrice,
            rentalStartDate: rentalStart,
            rentalEndDate: rentalEnd,
            quantity: quantity);

        if (warnings.Any())
            return Json(new { success = false, message = string.Join(" ", warnings) });

        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
        var addedItem = cart
            .Where(i => i.ProductId == product.Id)
            .OrderByDescending(i => i.Id)
            .FirstOrDefault();

        var useHoldTimer = _settings.EnableCartHoldTimer && config.EnableCartHoldTimer;
        if (useHoldTimer)
        {
            var hold = await _bookingService.TryPlaceCartHoldAsync(
                customer.Id, store.Id, product.Id, startUtc, endUtc, quantity, addedItem?.Id);
            if (!hold.Success)
            {
                if (addedItem != null)
                    await _shoppingCartService.DeleteShoppingCartItemAsync(addedItem);
                return Json(new { success = false, message = "That slot was just taken. Please pick another date or time." });
            }
        }

        var selections = await _genericAttributeService.GetAttributeAsync<string>(customer, BookingSystemDefaults.BookingCartSelectionsAttribute, store.Id)
            ?? "[]";
        var list = JsonSerializer.Deserialize<List<BookingCartSelection>>(selections) ?? new List<BookingCartSelection>();
        list.RemoveAll(x => x.ProductId == product.Id);
        list.Add(new BookingCartSelection
        {
            ProductId = product.Id,
            StartDateUtc = startUtc,
            EndDateUtc = endUtc,
            SelectedAddonIds = addonIds,
            Quantity = quantity,
            GuestCount = Math.Max(0, request.GuestCount)
        });
        await _genericAttributeService.SaveAttributeAsync(customer, BookingSystemDefaults.BookingCartSelectionsAttribute, JsonSerializer.Serialize(list), store.Id);

        string message;
        if (useHoldTimer)
        {
            var holdMinutes = _settings.CartHoldMinutes > 0 ? _settings.CartHoldMinutes : 15;
            if (config.BookingType is BookingType.Accommodation or BookingType.Rental)
                holdMinutes = Math.Max(holdMinutes, 15);

            var holdWarning = await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Cart.HoldWarning");
            if (string.IsNullOrWhiteSpace(holdWarning) || holdWarning.StartsWith("NopStation.Plugins.BookingSystem.", StringComparison.Ordinal))
                holdWarning = "If you do not place the order and pay within {0} minutes, this booking will be released and someone else can take the slot.";
            message = string.Format(holdWarning, holdMinutes);
        }
        else
        {
            var added = await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Cart.Added");
            message = string.IsNullOrWhiteSpace(added) || added.StartsWith("NopStation.Plugins.BookingSystem.", StringComparison.Ordinal)
                ? "Added to your cart."
                : added;
        }

        return Json(new
        {
            success = true,
            message,
            redirectUrl = "/cart"
        });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> JoinWaitlist(int productId, string requestedStart, string requestedEnd = null)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        if (customer == null || !await _customerService.IsRegisteredAsync(customer))
            return Json(new { success = false, message = "Please log in to join the waitlist." });

        var config = await _bookingService.GetBookingProductConfigByProductIdAsync(productId);
        if (config == null)
            return Json(new { success = false, message = "Product configuration not found." });

        var startUtc = await TryParseBookingDateUtcAsync(requestedStart);
        if (!startUtc.HasValue)
            return Json(new { success = false, message = "Pick a date or session first." });

        if (startUtc.Value < DateTime.UtcNow)
            return Json(new { success = false, message = "That session has already started." });

        var endUtc = await TryParseBookingDateUtcAsync(requestedEnd);
        var slotEnd = endUtc ?? (config.SlotLengthMinutes > 0
            ? startUtc.Value.AddMinutes(Math.Max(config.SlotLengthMinutes, 60))
            : startUtc.Value.AddDays(1));

        if (await _bookingService.IsSlotAvailableAsync(productId, startUtc.Value, slotEnd, 1, customer.Id))
            return Json(new { success = false, message = "This session still has open seats. Book it instead of joining the waitlist." });

        try
        {
            await _waitlistService.JoinWaitlistAsync(customer.Id, config.Id, startUtc.Value, endUtc);
            return Json(new { success = true, message = "You're on the waitlist. We'll email you if a seat opens." });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> ClaimSlot(string token)
    {
        var entry = await _waitlistService.GetWaitlistEntryByTokenAsync(token);
        if (entry == null)
            return Content("Waitlist claim token is invalid or has expired.");

        var success = await _waitlistService.ClaimWaitlistOfferAsync(token);
        if (!success)
            return Content("Waitlist claim token is invalid or has expired.");

        var config = await _bookingService.GetBookingProductConfigByIdAsync(entry.BookingProductConfigId);
        var product = config != null ? await _productService.GetProductByIdAsync(config.ProductId) : null;
        if (product == null)
            return RedirectToAction("Index", "Home");

        var seName = await _urlRecordService.GetSeNameAsync(product);
        var localStart = await _dateTimeHelper.ConvertToUserTimeAsync(entry.RequestedStartDateTimeUtc, DateTimeKind.Utc);
        var date = localStart.ToString("yyyy-MM-dd");
        var start = ToUtcIso(entry.RequestedStartDateTimeUtc);
        return LocalRedirect($"/{seName}?date={date}&start={Uri.EscapeDataString(start)}&claimed=1");
    }

    [HttpGet]
    public async Task<IActionResult> GetMonthAvailability(int productId, int year, int month, int durationMinutes = 0)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var (days, bookedDays) = await _bookingService.GetMonthSlotCountsAsync(productId, year, month, customer?.Id, durationMinutes);
        return Json(new
        {
            success = true,
            days,
            bookedDays,
            showBookedTimeSlots = _settings.ShowBookedTimeSlots
        });
    }

    [HttpGet]
    public async Task<IActionResult> MyBookings()
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        if (customer == null || !await _customerService.IsRegisteredAsync(customer))
            return Challenge();

        var model = new CustomerBookingListModel();
        var orders = await _orderService.SearchOrdersAsync(customerId: customer.Id, pageIndex: 0, pageSize: 100);
        foreach (var order in orders)
        {
            var items = await _orderService.GetOrderItemsAsync(order.Id);
            foreach (var item in items)
            {
                var details = await _bookingService.GetBookingOrderItemDetailsByOrderItemIdAsync(item.Id);
                if (details == null)
                    continue;

                var product = await _productService.GetProductByIdAsync(item.ProductId);
                var config = await _bookingService.GetBookingProductConfigByIdAsync(details.BookingProductConfigId);
                var pass = await _qrScanService.GetPassByOrderItemIdAsync(item.Id);
                var guestCount = 0;
                var qty = item.Quantity;
                if (!string.IsNullOrWhiteSpace(details.AttendeeDataJson))
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(details.AttendeeDataJson);
                        if (doc.RootElement.TryGetProperty("GuestCount", out var g))
                            guestCount = g.GetInt32();
                        if (doc.RootElement.TryGetProperty("Quantity", out var q))
                            qty = q.GetInt32();
                    }
                    catch
                    {
                        // ignore malformed attendee payload
                    }
                }

                var canReschedule = _settings.EnableCustomerSelfReschedule
                    && details.BookingStatus is BookingStatus.Pending or BookingStatus.Confirmed
                    && details.StartDateTimeUtc > DateTime.UtcNow.AddHours(_settings.RescheduleCutoffHours);
                var canCancel = details.BookingStatus is BookingStatus.Pending or BookingStatus.Confirmed
                    && details.StartDateTimeUtc > DateTime.UtcNow.AddHours(Math.Max(1, _settings.RescheduleCutoffHours));
                var timed = config?.SlotLengthMinutes > 0;
                var seName = product != null ? await _urlRecordService.GetSeNameAsync(product) : string.Empty;

                model.Bookings.Add(new CustomerBookingItemModel
                {
                    BookingId = details.Id,
                    OrderId = order.Id,
                    OrderItemId = item.Id,
                    ProductName = product?.Name ?? "Booking",
                    ProductUrl = string.IsNullOrEmpty(seName) ? "#" : "/" + seName,
                    OrderUrl = $"/orderdetails/{order.Id}",
                    StartDateTimeUtc = details.StartDateTimeUtc,
                    EndDateTimeUtc = details.EndDateTimeUtc,
                    RescheduleStartLocal = (await _dateTimeHelper.ConvertToUserTimeAsync(details.StartDateTimeUtc, DateTimeKind.Utc)).ToString("yyyy-MM-ddTHH:mm"),
                    RescheduleEndLocal = (await _dateTimeHelper.ConvertToUserTimeAsync(details.EndDateTimeUtc, DateTimeKind.Utc)).ToString("yyyy-MM-ddTHH:mm"),
                    SlotSummary = await FormatBookingWindowAsync(details.StartDateTimeUtc, details.EndDateTimeUtc, timed),
                    BookingStatus = details.BookingStatus.ToString(),
                    StatusCss = details.BookingStatus switch
                    {
                        BookingStatus.Confirmed => "is-ok",
                        BookingStatus.Pending => "is-hold",
                        BookingStatus.Cancelled => "is-off",
                        BookingStatus.PickedUp => "is-ok",
                        _ => "is-muted"
                    },
                    BookingTypeName = config?.BookingType.ToString() ?? "",
                    PassGuid = pass?.PassGuid,
                    CanReschedule = canReschedule,
                    CanCancel = canCancel,
                    UsesTimeSlots = timed,
                    GuestCount = guestCount,
                    Quantity = qty
                });
            }
        }

        model.Bookings = model.Bookings
            .OrderBy(b => b.BookingStatus == "Cancelled" ? 1 : 0)
            .ThenBy(b => b.StartDateTimeUtc)
            .ToList();

        var waitlist = await _waitlistService.GetWaitlistEntriesByCustomerIdAsync(customer.Id);
        foreach (var entry in waitlist.Where(w => w.Status is WaitlistEntryStatus.Waiting or WaitlistEntryStatus.Notified or WaitlistEntryStatus.Claimed))
        {
            var config = await _bookingService.GetBookingProductConfigByIdAsync(entry.BookingProductConfigId);
            var product = config != null ? await _productService.GetProductByIdAsync(config.ProductId) : null;
            var seName = product != null ? await _urlRecordService.GetSeNameAsync(product) : string.Empty;
            var timed = config?.SlotLengthMinutes > 0;
            var end = entry.RequestedEndDateTimeUtc > entry.RequestedStartDateTimeUtc
                ? entry.RequestedEndDateTimeUtc
                : entry.RequestedStartDateTimeUtc.AddHours(1);
            model.Waitlist.Add(new CustomerWaitlistItemModel
            {
                ProductName = product?.Name ?? "Waitlisted session",
                ProductUrl = string.IsNullOrEmpty(seName) ? "#" : "/" + seName,
                SlotSummary = await FormatBookingWindowAsync(entry.RequestedStartDateTimeUtc, end, timed),
                Status = entry.Status.ToString(),
                StatusCss = entry.Status == WaitlistEntryStatus.Notified ? "is-hold" : "is-muted",
                ClaimUrl = entry.Status == WaitlistEntryStatus.Notified
                    ? $"/booking/claim-slot?token={entry.UniqueReservationToken}"
                    : null
            });
        }

        return View("~/Plugins/NopStation.Plugin.Misc.BookingSystem/Views/BookingPublic/MyBookings.cshtml", model);
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Reschedule([FromBody] BookingAddToCartRequestModel request)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        if (customer == null || !await _customerService.IsRegisteredAsync(customer))
            return Json(new { success = false, message = "Please log in to reschedule." });

        if (!_settings.EnableCustomerSelfReschedule)
            return Json(new { success = false, message = "Rescheduling is disabled." });

        var parsedStart = await TryParseBookingDateUtcAsync(request?.StartDate);
        var parsedEnd = await TryParseBookingDateUtcAsync(request?.EndDate);
        if (request == null || request.BookingId <= 0 || !parsedStart.HasValue || !parsedEnd.HasValue)
            return Json(new { success = false, message = "Invalid dates." });

        var startUtc = parsedStart.Value;
        var endUtc = parsedEnd.Value;

        var details = await _bookingService.GetBookingOrderItemDetailsByIdAsync(request.BookingId);
        if (details == null)
            return Json(new { success = false, message = "Booking not found." });

        var orderItem = await _orderService.GetOrderItemByIdAsync(details.OrderItemId);
        var order = orderItem != null ? await _orderService.GetOrderByIdAsync(orderItem.OrderId) : null;
        if (order == null || order.CustomerId != customer.Id)
            return Json(new { success = false, message = "Booking not found." });

        if (details.BookingStatus is BookingStatus.Cancelled or BookingStatus.Returned)
            return Json(new { success = false, message = "This booking is already closed." });

        if (details.StartDateTimeUtc <= DateTime.UtcNow.AddHours(_settings.RescheduleCutoffHours))
            return Json(new { success = false, message = "This booking can no longer be rescheduled." });

        if (!await _bookingService.IsSlotAvailableAsync(orderItem.ProductId, startUtc, endUtc, Math.Max(1, orderItem.Quantity), customer.Id, details.Id))
            return Json(new { success = false, message = "The new slot is not available." });

        details.StartDateTimeUtc = startUtc;
        details.EndDateTimeUtc = endUtc;
        await _bookingService.UpdateBookingOrderItemDetailsAsync(details);

        orderItem.RentalStartDateUtc = startUtc;
        orderItem.RentalEndDateUtc = endUtc;
        await _orderService.UpdateOrderItemAsync(orderItem);

        return Json(new { success = true, message = "Booking rescheduled." });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> CancelBooking([FromBody] BookingAddToCartRequestModel request)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        if (customer == null || !await _customerService.IsRegisteredAsync(customer))
            return Json(new { success = false, message = "Please log in to cancel." });

        if (request == null || request.BookingId <= 0)
            return Json(new { success = false, message = "Booking not found." });

        var details = await _bookingService.GetBookingOrderItemDetailsByIdAsync(request.BookingId);
        if (details == null)
            return Json(new { success = false, message = "Booking not found." });

        var orderItem = await _orderService.GetOrderItemByIdAsync(details.OrderItemId);
        var order = orderItem != null ? await _orderService.GetOrderByIdAsync(orderItem.OrderId) : null;
        if (order == null || order.CustomerId != customer.Id)
            return Json(new { success = false, message = "Booking not found." });

        if (details.BookingStatus is BookingStatus.Cancelled or BookingStatus.Returned)
            return Json(new { success = false, message = "This booking is already closed." });

        if (details.StartDateTimeUtc <= DateTime.UtcNow.AddHours(Math.Max(1, _settings.RescheduleCutoffHours)))
            return Json(new { success = false, message = "This booking can no longer be cancelled online." });

        details.BookingStatus = BookingStatus.Cancelled;
        await _bookingService.UpdateBookingOrderItemDetailsAsync(details);
        await _waitlistService.ProcessAutoPromotionOnCancellationAsync(details.BookingProductConfigId, details.StartDateTimeUtc);

        return Json(new { success = true, message = "Booking cancelled. The slot is now available for someone else." });
    }

    [HttpGet]
    public async Task<IActionResult> DigitalPass(string guid)
    {
        var pass = await _qrScanService.GetPassByGuidAsync(guid);
        if (pass == null)
            return NotFound();

        var details = await _bookingService.GetBookingOrderItemDetailsByIdAsync(pass.BookingOrderItemDetailsId);
        var orderItem = details != null ? await _orderService.GetOrderItemByIdAsync(details.OrderItemId) : null;
        var order = orderItem != null ? await _orderService.GetOrderByIdAsync(orderItem.OrderId) : null;
        var product = orderItem != null ? await _productService.GetProductByIdAsync(orderItem.ProductId) : null;
        var config = details != null ? await _bookingService.GetBookingProductConfigByIdAsync(details.BookingProductConfigId) : null;
        var customer = order != null ? await _customerService.GetCustomerByIdAsync(order.CustomerId) : null;

        var current = await _workContext.GetCurrentCustomerAsync();
        if (order != null && current != null && order.CustomerId != current.Id && !await _customerService.IsAdminAsync(current))
            return Challenge();

        var timed = config?.SlotLengthMinutes > 0;
        var startDisplay = details?.StartDateTimeUtc ?? default;
        var endDisplay = details?.EndDateTimeUtc ?? default;

        var model = new DigitalPassModel
        {
            PassGuid = pass.PassGuid,
            PassStatus = pass.PassStatus.ToString(),
            EncryptedSignature = pass.EncryptedSignature,
            QrCodeDataUrl = $"https://api.qrserver.com/v1/create-qr-code/?size=250x250&data={Uri.EscapeDataString(pass.PassGuid + ":" + pass.EncryptedSignature)}",
            OrderId = order?.CustomOrderNumber ?? order?.Id.ToString(),
            ProductName = product?.Name,
            CustomerName = customer != null ? await _customerService.GetCustomerFullNameAsync(customer) : null,
            StartDateTimeUtc = details?.StartDateTimeUtc ?? default,
            EndDateTimeUtc = details?.EndDateTimeUtc ?? default,
            SlotSummary = details != null ? await FormatBookingWindowAsync(startDisplay, endDisplay, timed) : null,
            BookingTypeName = config?.BookingType.ToString()
        };

        return View("~/Plugins/NopStation.Plugin.Misc.BookingSystem/Views/BookingPublic/PassDetails.cshtml", model);
    }

    private async Task<string> FormatBookingWindowAsync(DateTime startUtc, DateTime endUtc, bool timed)
    {
        var start = await _dateTimeHelper.ConvertToUserTimeAsync(startUtc, DateTimeKind.Utc);
        var end = await _dateTimeHelper.ConvertToUserTimeAsync(endUtc, DateTimeKind.Utc);

        if (!timed)
        {
            var lastNight = end.TimeOfDay == TimeSpan.Zero ? end.AddDays(-1) : end;
            return start.Date == lastNight.Date
                ? start.ToString("ddd, MMM d, yyyy")
                : $"{start:MMM d} – {lastNight:MMM d, yyyy}";
        }

        return start.Date == end.Date
            ? $"{start:ddd, MMM d} · {start:h:mm tt} – {end:h:mm tt}"
            : $"{start:MMM d, h:mm tt} – {end:MMM d, h:mm tt}";
    }

    #endregion
}
