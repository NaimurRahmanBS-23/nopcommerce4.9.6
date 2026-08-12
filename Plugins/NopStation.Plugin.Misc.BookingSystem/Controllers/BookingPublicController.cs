using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Orders;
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
        _settings = settings;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// Slot values from /booking/availability are UTC wall-clock without a 'Z'.
    /// Treat unspecified values as UTC so validation matches the slot picker.
    /// </summary>
    private static bool TryParseBookingDateUtc(string value, out DateTime utc)
    {
        utc = default;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        if (!DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt) &&
            !DateTime.TryParse(value, out dt))
            return false;

        utc = dt.Kind switch
        {
            DateTimeKind.Utc => dt,
            DateTimeKind.Local => dt.ToUniversalTime(),
            _ => DateTime.SpecifyKind(dt, DateTimeKind.Utc)
        };
        return true;
    }

    #endregion

    #region Methods

    [HttpGet]
    public async Task<IActionResult> GetAvailability(int productId, DateTime startDate, DateTime endDate, int durationMinutes = 0)
    {
        // Date-only values from the widget should be treated as UTC calendar days
        DateTime startUtc;
        DateTime endUtc;
        if (startDate.TimeOfDay == TimeSpan.Zero && endDate.TimeOfDay == TimeSpan.Zero)
        {
            startUtc = DateTime.SpecifyKind(startDate.Date, DateTimeKind.Utc);
            endUtc = DateTime.SpecifyKind(endDate.Date, DateTimeKind.Utc);
            if (endUtc <= startUtc)
                endUtc = startUtc.AddDays(1);
        }
        else
        {
            startUtc = DateTime.SpecifyKind(startDate, DateTimeKind.Utc);
            endUtc = DateTime.SpecifyKind(endDate, DateTimeKind.Utc);
            if (startDate.Kind == DateTimeKind.Local)
                startUtc = startDate.ToUniversalTime();
            if (endDate.Kind == DateTimeKind.Local)
                endUtc = endDate.ToUniversalTime();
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
            slots = timedSlots
                .Where(s => showBooked || s.IsAvailable)
                .Select(s => new
                {
                    value = s.StartUtc.ToString("yyyy-MM-ddTHH:mm:ss"),
                    label = s.StartUtc.ToString("h:mm tt"),
                    endValue = s.EndUtc.ToString("yyyy-MM-ddTHH:mm:ss"),
                    endLabel = s.EndUtc.ToString("h:mm tt"),
                    remaining = s.Remaining,
                    capacity = s.Capacity,
                    bookedQuantity = s.BookedQuantity,
                    booked = !s.IsAvailable
                }).ToList();
        }
        else
        {
            slots = (await _bookingService.GetAvailableSlotsAsync(productId, startUtc, endUtc, customer?.Id, durationMinutes))
                .Select(s => new
                {
                    value = s.ToString("yyyy-MM-ddTHH:mm:ss"),
                    label = s.ToString("ddd, MMM d"),
                    endValue = s.AddMinutes(durationMinutes).ToString("yyyy-MM-ddTHH:mm:ss"),
                    endLabel = s.AddMinutes(durationMinutes).ToString("ddd, MMM d"),
                    remaining = 1,
                    capacity = 1,
                    bookedQuantity = 0,
                    booked = false
                }).ToList();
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

        if (!TryParseBookingDateUtc(request.StartDate, out var startUtc) || !TryParseBookingDateUtc(request.EndDate, out var endUtc))
            return Json(new { success = false, message = "Invalid date format." });

        var price = await _bookingService.CalculateBookingPriceAsync(
            request.ProductId,
            startUtc,
            endUtc,
            request.SelectedAddonIds,
            request.Quantity);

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

        if (!TryParseBookingDateUtc(request.StartDate, out var startUtc) || !TryParseBookingDateUtc(request.EndDate, out var endUtc))
            return Json(new { success = false, message = "Invalid date format." });

        if (endUtc <= startUtc)
            return Json(new { success = false, message = "End must be after start." });

        var product = await _productService.GetProductByIdAsync(request.ProductId);
        if (product == null || product.Deleted || !product.Published)
            return Json(new { success = false, message = "Product not found." });

        var config = await _bookingService.GetBookingProductConfigByProductIdAsync(product.Id);
        if (config == null || !config.Enabled)
            return Json(new { success = false, message = "This product is not bookable." });

        var quantity = Math.Max(1, request.Quantity);
        var customerForHold = await _workContext.GetCurrentCustomerAsync();
        if (!await _bookingService.IsSlotAvailableAsync(product.Id, startUtc, endUtc, quantity, customerForHold?.Id))
            return Json(new { success = false, message = "Selected slot is not available." });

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

        var warnings = await _shoppingCartService.AddToCartAsync(
            customer,
            product,
            ShoppingCartType.ShoppingCart,
            store.Id,
            attributesXml: null,
            customerEnteredPrice: decimal.Zero,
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

        var hold = await _bookingService.TryPlaceCartHoldAsync(
            customer.Id, store.Id, product.Id, startUtc, endUtc, quantity, addedItem?.Id);
        if (!hold.Success)
        {
            if (addedItem != null)
                await _shoppingCartService.DeleteShoppingCartItemAsync(addedItem);
            return Json(new { success = false, message = "That slot was just taken. Please pick another date or time." });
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
            SelectedAddonIds = request.SelectedAddonIds ?? new List<int>(),
            Quantity = quantity,
            GuestCount = Math.Max(0, request.GuestCount)
        });
        await _genericAttributeService.SaveAttributeAsync(customer, BookingSystemDefaults.BookingCartSelectionsAttribute, JsonSerializer.Serialize(list), store.Id);

        var holdMinutes = _settings.CartHoldMinutes > 0 ? _settings.CartHoldMinutes : 15;
        if (config.BookingType is BookingType.Accommodation or BookingType.Rental)
            holdMinutes = Math.Max(holdMinutes, 15);

        var holdWarning = await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Cart.HoldWarning");
        if (string.IsNullOrWhiteSpace(holdWarning) || holdWarning.StartsWith("NopStation.Plugins.BookingSystem.", StringComparison.Ordinal))
            holdWarning = "If you do not place the order and pay within {0} minutes, this booking will be released and someone else can take the slot.";

        return Json(new
        {
            success = true,
            message = string.Format(holdWarning, holdMinutes),
            redirectUrl = "/cart"
        });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> JoinWaitlist(int productId, DateTime requestedStart)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        if (customer == null || !await _customerService.IsRegisteredAsync(customer))
            return Json(new { success = false, message = "Please log in to join the waitlist." });

        var config = await _bookingService.GetBookingProductConfigByProductIdAsync(productId);
        if (config == null)
            return Json(new { success = false, message = "Product configuration not found." });

        try
        {
            await _waitlistService.JoinWaitlistAsync(customer.Id, config.Id, requestedStart.ToUniversalTime());
            return Json(new { success = true, message = "Successfully joined the waitlist! We will notify you when a slot opens." });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> ClaimSlot(string token)
    {
        var success = await _waitlistService.ClaimWaitlistOfferAsync(token);
        if (!success)
            return Content("Waitlist claim token is invalid or has expired.");

        return RedirectToAction("Index", "Home");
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

                model.Bookings.Add(new CustomerBookingItemModel
                {
                    BookingId = details.Id,
                    OrderId = order.Id,
                    OrderItemId = item.Id,
                    ProductName = product?.Name ?? "Booking",
                    StartDateTimeUtc = details.StartDateTimeUtc,
                    EndDateTimeUtc = details.EndDateTimeUtc,
                    BookingStatus = details.BookingStatus.ToString(),
                    BookingTypeName = config?.BookingType.ToString() ?? "",
                    PassGuid = pass?.PassGuid,
                    CanReschedule = canReschedule,
                    GuestCount = guestCount,
                    Quantity = qty
                });
            }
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

        if (request == null || request.BookingId <= 0 ||
            !TryParseBookingDateUtc(request.StartDate, out var startUtc) ||
            !TryParseBookingDateUtc(request.EndDate, out var endUtc))
            return Json(new { success = false, message = "Invalid dates." });

        var details = await _bookingService.GetBookingOrderItemDetailsByIdAsync(request.BookingId);
        if (details == null)
            return Json(new { success = false, message = "Booking not found." });

        var orderItem = await _orderService.GetOrderItemByIdAsync(details.OrderItemId);
        var order = orderItem != null ? await _orderService.GetOrderByIdAsync(orderItem.OrderId) : null;
        if (order == null || order.CustomerId != customer.Id)
            return Json(new { success = false, message = "Booking not found." });

        if (details.StartDateTimeUtc <= DateTime.UtcNow.AddHours(_settings.RescheduleCutoffHours))
            return Json(new { success = false, message = "This booking can no longer be rescheduled." });

        if (!await _bookingService.IsSlotAvailableAsync(orderItem.ProductId, startUtc, endUtc, Math.Max(1, orderItem.Quantity)))
            return Json(new { success = false, message = "The new slot is not available." });

        details.StartDateTimeUtc = startUtc;
        details.EndDateTimeUtc = endUtc;
        await _bookingService.UpdateBookingOrderItemDetailsAsync(details);

        orderItem.RentalStartDateUtc = startUtc;
        orderItem.RentalEndDateUtc = endUtc;
        await _orderService.UpdateOrderItemAsync(orderItem);

        return Json(new { success = true, message = "Booking rescheduled." });
    }

    [HttpGet]
    public async Task<IActionResult> DigitalPass(string guid)
    {
        var pass = await _qrScanService.GetPassByGuidAsync(guid);
        if (pass == null)
            return NotFound();

        var model = new DigitalPassModel
        {
            PassGuid = pass.PassGuid,
            PassStatus = pass.PassStatus.ToString(),
            EncryptedSignature = pass.EncryptedSignature,
            QrCodeDataUrl = $"https://api.qrserver.com/v1/create-qr-code/?size=250x250&data={pass.PassGuid}:{pass.EncryptedSignature}"
        };

        return View("~/Plugins/NopStation.Plugin.Misc.BookingSystem/Views/BookingPublic/PassDetails.cshtml", model);
    }

    #endregion
}
