using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Services.Seo;
using Nop.Web.Framework.Components;
using Nop.Web.Framework.Infrastructure;
using NopStation.Plugin.Misc.BookingSystem.Domains;
using NopStation.Plugin.Misc.BookingSystem.Models;
using NopStation.Plugin.Misc.BookingSystem.Services;

namespace NopStation.Plugin.Misc.BookingSystem.Components;

public class BookingCartHoldNoticeViewComponent : NopViewComponent
{
    private readonly IBookingService _bookingService;
    private readonly IShoppingCartService _shoppingCartService;
    private readonly IProductService _productService;
    private readonly IUrlRecordService _urlRecordService;
    private readonly IWorkContext _workContext;
    private readonly IStoreContext _storeContext;
    private readonly ILocalizationService _localizationService;
    private readonly IGenericAttributeService _genericAttributeService;
    private readonly IPriceFormatter _priceFormatter;
    private readonly IDateTimeHelper _dateTimeHelper;
    private readonly BookingSystemSettings _settings;

    public BookingCartHoldNoticeViewComponent(
        IBookingService bookingService,
        IShoppingCartService shoppingCartService,
        IProductService productService,
        IUrlRecordService urlRecordService,
        IWorkContext workContext,
        IStoreContext storeContext,
        ILocalizationService localizationService,
        IGenericAttributeService genericAttributeService,
        IPriceFormatter priceFormatter,
        IDateTimeHelper dateTimeHelper,
        BookingSystemSettings settings)
    {
        _bookingService = bookingService;
        _shoppingCartService = shoppingCartService;
        _productService = productService;
        _urlRecordService = urlRecordService;
        _workContext = workContext;
        _storeContext = storeContext;
        _localizationService = localizationService;
        _genericAttributeService = genericAttributeService;
        _priceFormatter = priceFormatter;
        _dateTimeHelper = dateTimeHelper;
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
        var selections = await LoadSelectionsAsync(customer, store.Id);
        var lines = new List<BookingCartHoldLineModel>();

        foreach (var sci in cart)
        {
            var config = await _bookingService.GetBookingProductConfigByProductIdAsync(sci.ProductId);
            if (config is not { Enabled: true })
                continue;

            var product = await _productService.GetProductByIdAsync(sci.ProductId);
            if (product == null)
                continue;

            var showTimer = _settings.EnableCartHoldTimer && config.EnableCartHoldTimer;
            var hold = showTimer
                ? await _bookingService.GetActiveCartHoldAsync(customer.Id, store.Id, sci.ProductId, sci.Id)
                : null;
            var selection = selections.FirstOrDefault(s => s.ProductId == sci.ProductId);
            var seName = await _urlRecordService.GetSeNameAsync(product);
            var start = hold?.StartDateTimeUtc ?? selection?.StartDateUtc ?? sci.RentalStartDateUtc;
            var end = hold?.EndDateTimeUtc ?? selection?.EndDateUtc ?? sci.RentalEndDateUtc;
            var quantity = selection?.Quantity > 0 ? selection.Quantity : sci.Quantity;
            var guestCount = selection?.GuestCount ?? 0;

            lines.Add(new BookingCartHoldLineModel
            {
                ShoppingCartItemId = sci.Id,
                ProductId = product.Id,
                ProductName = product.Name,
                ProductUrl = "/" + (seName ?? string.Empty).Trim('/'),
                SlotSummary = await FormatSlotAsync(start, end, config.SlotLengthMinutes > 0),
                QuantitySummary = FormatQuantity(config.BookingType, quantity, guestCount),
                AddonsSummary = await FormatAddonsAsync(config.Id, selection?.SelectedAddonIds, quantity, start, end),
                RemainingSeconds = hold == null
                    ? 0
                    : (int)Math.Max(0, (hold.ExpiresAtUtc - DateTime.UtcNow).TotalSeconds),
                ShowTimer = showTimer,
                Expired = showTimer && hold == null
            });
        }

        if (lines.Count == 0)
            return Content(string.Empty);

        var timed = lines.Where(l => l.ShowTimer).ToList();
        var hasExpired = timed.Any(l => l.Expired);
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

    private async Task<List<BookingCartSelection>> LoadSelectionsAsync(Nop.Core.Domain.Customers.Customer customer, int storeId)
    {
        var json = await _genericAttributeService.GetAttributeAsync<string>(
            customer, BookingSystemDefaults.BookingCartSelectionsAttribute, storeId) ?? "[]";
        try
        {
            return JsonSerializer.Deserialize<List<BookingCartSelection>>(json) ?? new List<BookingCartSelection>();
        }
        catch (JsonException)
        {
            return new List<BookingCartSelection>();
        }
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
            return start.Date == end.Date
                ? $"{start:MMM d, h:mm tt} – {end:h:mm tt}"
                : $"{start:MMM d, h:mm tt} – {end:MMM d, h:mm tt}";

        return start.Date == end.Date
            ? start.ToString("MMM d, yyyy")
            : $"{start:MMM d} – {end:MMM d, yyyy}";
    }

    private static string FormatQuantity(BookingType type, int quantity, int guestCount)
    {
        return type switch
        {
            BookingType.Event => quantity == 1 ? "1 ticket" : $"{quantity} tickets",
            BookingType.Accommodation => guestCount > 0
                ? (guestCount == 1 ? "1 guest" : $"{guestCount} guests")
                : (quantity == 1 ? "1 guest" : $"{quantity} guests"),
            BookingType.Rental => quantity == 1 ? "1 unit" : $"{quantity} units",
            _ => quantity > 1 ? $"Qty {quantity}" : string.Empty
        };
    }

    private async Task<string> FormatAddonsAsync(int configId, IList<int> selectedAddonIds, int quantity, DateTime? startUtc, DateTime? endUtc)
    {
        if (selectedAddonIds == null || selectedAddonIds.Count == 0)
            return string.Empty;

        var addons = await _bookingService.GetAddonExtrasByConfigIdAsync(configId);
        if (addons == null || addons.Count == 0)
            return string.Empty;

        var durationDays = 1d;
        if (startUtc.HasValue && endUtc.HasValue)
            durationDays = Math.Max(1, Math.Ceiling((endUtc.Value - startUtc.Value).TotalDays));

        var parts = new List<string>();
        foreach (var addon in addons.Where(a => selectedAddonIds.Contains(a.Id)))
        {
            var cost = addon.BillingType switch
            {
                AddonBillingType.PerPerson => addon.Price * Math.Max(1, quantity),
                AddonBillingType.PerDay => addon.Price * (decimal)durationDays,
                _ => addon.Price
            };
            var formatted = await _priceFormatter.FormatPriceAsync(cost);
            parts.Add($"{addon.Name} (+{formatted})");
        }

        return string.Join(" · ", parts);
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
