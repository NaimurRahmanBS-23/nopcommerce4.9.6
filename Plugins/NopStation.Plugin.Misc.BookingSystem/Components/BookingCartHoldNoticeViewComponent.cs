using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Services.Catalog;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Services.Seo;
using Nop.Web.Framework.Components;
using Nop.Web.Framework.Infrastructure;
using NopStation.Plugin.Misc.BookingSystem.Models;
using NopStation.Plugin.Misc.BookingSystem.Services;

namespace NopStation.Plugin.Misc.BookingSystem.Components;

public class BookingCartHoldNoticeViewComponent : NopViewComponent
{
    private readonly IBookingService _bookingService;
    private readonly IShoppingCartService _shoppingCartService;
    private readonly IProductService _productService;
    private readonly IUrlRecordService _urlRecordService;
    private readonly IDateTimeHelper _dateTimeHelper;
    private readonly IWorkContext _workContext;
    private readonly IStoreContext _storeContext;
    private readonly ILocalizationService _localizationService;
    private readonly BookingSystemSettings _settings;

    public BookingCartHoldNoticeViewComponent(
        IBookingService bookingService,
        IShoppingCartService shoppingCartService,
        IProductService productService,
        IUrlRecordService urlRecordService,
        IDateTimeHelper dateTimeHelper,
        IWorkContext workContext,
        IStoreContext storeContext,
        ILocalizationService localizationService,
        BookingSystemSettings settings)
    {
        _bookingService = bookingService;
        _shoppingCartService = shoppingCartService;
        _productService = productService;
        _urlRecordService = urlRecordService;
        _dateTimeHelper = dateTimeHelper;
        _workContext = workContext;
        _storeContext = storeContext;
        _localizationService = localizationService;
        _settings = settings;
    }

    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
    {
        if (!IsHoldNoticeZone(widgetZone))
            return Content(string.Empty);

        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        if (customer == null || store == null)
            return Content(string.Empty);

        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
        var lines = new List<BookingCartHoldLineModel>();

        foreach (var sci in cart)
        {
            var config = await _bookingService.GetBookingProductConfigByProductIdAsync(sci.ProductId);
            if (config is not { Enabled: true })
                continue;

            var product = await _productService.GetProductByIdAsync(sci.ProductId);
            if (product == null)
                continue;

            var hold = await _bookingService.GetActiveCartHoldAsync(customer.Id, store.Id, sci.ProductId, sci.Id);
            var seName = await _urlRecordService.GetSeNameAsync(product);
            var start = hold?.StartDateTimeUtc ?? sci.RentalStartDateUtc;
            var end = hold?.EndDateTimeUtc ?? sci.RentalEndDateUtc;

            lines.Add(new BookingCartHoldLineModel
            {
                ShoppingCartItemId = sci.Id,
                ProductId = product.Id,
                ProductName = product.Name,
                ProductUrl = "/" + (seName ?? string.Empty).Trim('/'),
                SlotSummary = await FormatSlotAsync(start, end, config.SlotLengthMinutes > 0),
                RemainingSeconds = hold == null
                    ? 0
                    : (int)Math.Max(0, (hold.ExpiresAtUtc - DateTime.UtcNow).TotalSeconds),
                Expired = hold == null
            });
        }

        if (lines.Count == 0)
            return Content(string.Empty);

        var hasExpired = lines.Any(l => l.Expired);
        var warning = hasExpired
            ? await LocalizedAsync("NopStation.Plugins.BookingSystem.Cart.HoldExpiredBanner",
                "A booking in your cart has expired and that slot was released. Book again from the product page.")
            : await LocalizedAsync("NopStation.Plugins.BookingSystem.Cart.HoldLineHint",
                "Each booking shows a timer. Place and pay the order before it expires or that slot will be released.");
        var title = hasExpired
            ? await LocalizedAsync("NopStation.Plugins.BookingSystem.Cart.HoldExpiredTitle", "A booking hold has expired")
            : await LocalizedAsync("NopStation.Plugins.BookingSystem.Cart.HoldTitle", "Pay before the timer on each booking runs out");

        return View("~/Plugins/NopStation.Plugin.Misc.BookingSystem/Views/Components/BookingCartHoldNotice/Default.cshtml",
            new BookingCartHoldNoticeModel
            {
                Title = title,
                WarningText = warning,
                HasExpiredItems = hasExpired,
                Items = lines,
                ItemsJson = JsonSerializer.Serialize(lines, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                })
            });
    }

    private async Task<string> FormatSlotAsync(DateTime? startUtc, DateTime? endUtc, bool timed)
    {
        if (!startUtc.HasValue)
            return string.Empty;

        var start = await _dateTimeHelper.ConvertToUserTimeAsync(startUtc.Value, DateTimeKind.Utc);
        if (!endUtc.HasValue)
            return timed ? start.ToString("MMM d, h:mm tt") : start.ToString("MMM d, yyyy");

        var end = await _dateTimeHelper.ConvertToUserTimeAsync(endUtc.Value, DateTimeKind.Utc);
        if (timed)
            return $"{start:MMM d, h:mm tt} – {end:h:mm tt}";

        return start.Date == end.Date
            ? start.ToString("MMM d, yyyy")
            : $"{start:MMM d} – {end:MMM d, yyyy}";
    }

    private async Task<string> LocalizedAsync(string key, string fallback)
    {
        var value = await _localizationService.GetResourceAsync(key);
        if (string.IsNullOrWhiteSpace(value) || value.StartsWith("NopStation.Plugins.BookingSystem.", StringComparison.Ordinal))
            return fallback;
        return value;
    }

    private static bool IsHoldNoticeZone(string widgetZone) =>
        string.Equals(widgetZone, PublicWidgetZones.OrderSummaryContentBefore, StringComparison.OrdinalIgnoreCase)
        || string.Equals(widgetZone, PublicWidgetZones.OpcContentBefore, StringComparison.OrdinalIgnoreCase);
}
