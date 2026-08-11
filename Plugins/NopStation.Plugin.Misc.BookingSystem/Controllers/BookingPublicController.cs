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
        IGenericAttributeService genericAttributeService)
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

        var slots = await _bookingService.GetAvailableSlotsAsync(productId, startUtc, endUtc);
        var config = await _bookingService.GetBookingProductConfigByProductIdAsync(productId);
        var slotLength = config?.SlotLengthMinutes > 0 ? config.SlotLengthMinutes : 1440;
        if (durationMinutes <= 0)
            durationMinutes = Math.Max(slotLength, config?.MinDuration > 0 ? config.MinDuration * 60 : slotLength);

        return Json(new
        {
            success = true,
            usesTimeSlots = config?.SlotLengthMinutes > 0,
            slotLengthMinutes = slotLength,
            durationMinutes,
            slots = slots.Select(s => new
            {
                value = s.ToString("yyyy-MM-ddTHH:mm:ss"),
                label = config?.SlotLengthMinutes > 0
                    ? s.ToString("h:mm tt")
                    : s.ToString("ddd, MMM d"),
                endValue = s.AddMinutes(durationMinutes).ToString("yyyy-MM-ddTHH:mm:ss"),
                endLabel = config?.SlotLengthMinutes > 0
                    ? s.AddMinutes(durationMinutes).ToString("h:mm tt")
                    : s.AddMinutes(durationMinutes).ToString("ddd, MMM d")
            }).ToList()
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

        if (!await _bookingService.IsSlotAvailableAsync(product.Id, startUtc, endUtc))
            return Json(new { success = false, message = "Selected slot is not available." });

        if (!product.IsRental)
        {
            product.IsRental = true;
            await _productService.UpdateProductAsync(product);
        }

        // Pass UTC wall-clock as Unspecified so values match the slot picker (availability is UTC-based)
        var rentalStart = DateTime.SpecifyKind(startUtc, DateTimeKind.Unspecified);
        var rentalEnd = DateTime.SpecifyKind(endUtc, DateTimeKind.Unspecified);

        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var warnings = await _shoppingCartService.AddToCartAsync(
            customer,
            product,
            ShoppingCartType.ShoppingCart,
            store.Id,
            attributesXml: null,
            customerEnteredPrice: decimal.Zero,
            rentalStartDate: rentalStart,
            rentalEndDate: rentalEnd,
            quantity: Math.Max(1, request.Quantity));

        if (warnings.Any())
            return Json(new { success = false, message = string.Join(" ", warnings) });

        var selections = await _genericAttributeService.GetAttributeAsync<string>(customer, BookingSystemDefaults.BookingCartSelectionsAttribute, store.Id)
            ?? "[]";
        var list = JsonSerializer.Deserialize<List<BookingCartSelection>>(selections) ?? new List<BookingCartSelection>();
        list.RemoveAll(x => x.ProductId == product.Id);
        list.Add(new BookingCartSelection
        {
            ProductId = product.Id,
            StartDateUtc = startUtc,
            EndDateUtc = endUtc,
            SelectedAddonIds = request.SelectedAddonIds ?? new List<int>()
        });
        await _genericAttributeService.SaveAttributeAsync(customer, BookingSystemDefaults.BookingCartSelectionsAttribute, JsonSerializer.Serialize(list), store.Id);

        return Json(new
        {
            success = true,
            message = "Booking added to cart.",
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
    public async Task<IActionResult> MyBookings()
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        if (customer == null || !await _customerService.IsRegisteredAsync(customer))
            return Challenge();

        return View("~/Plugins/NopStation.Plugin.Misc.BookingSystem/Views/BookingPublic/MyBookings.cshtml", new CustomerBookingListModel());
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
