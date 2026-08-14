using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Orders;
using Nop.Services.Catalog;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Web.Framework.Components;
using Nop.Web.Models.Catalog;
using NopStation.Plugin.Misc.BookingSystem.Domains;
using NopStation.Plugin.Misc.BookingSystem.Models;
using NopStation.Plugin.Misc.BookingSystem.Services;

namespace NopStation.Plugin.Misc.BookingSystem.Components;

public class BookingWidgetViewComponent : NopViewComponent
{
    private readonly IBookingService _bookingService;
    private readonly IProductService _productService;
    private readonly IShoppingCartService _shoppingCartService;
    private readonly IWorkContext _workContext;
    private readonly IStoreContext _storeContext;
    private readonly ILocalizationService _localizationService;
    private readonly BookingSystemSettings _settings;

    public BookingWidgetViewComponent(
        IBookingService bookingService,
        IProductService productService,
        IShoppingCartService shoppingCartService,
        IWorkContext workContext,
        IStoreContext storeContext,
        ILocalizationService localizationService,
        BookingSystemSettings settings)
    {
        _bookingService = bookingService;
        _productService = productService;
        _shoppingCartService = shoppingCartService;
        _workContext = workContext;
        _storeContext = storeContext;
        _localizationService = localizationService;
        _settings = settings;
    }

    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
    {
        var productId = 0;
        decimal basePrice = 0m;

        switch (additionalData)
        {
            case Product product:
                productId = product.Id;
                basePrice = product.Price;
                break;
            case ProductDetailsModel details:
                productId = details.Id;
                basePrice = details.ProductPrice?.PriceValue ?? 0m;
                break;
            default:
                return Content(string.Empty);
        }

        if (productId == 0)
            return Content(string.Empty);

        var config = await _bookingService.GetBookingProductConfigByProductIdAsync(productId);
        if (config == null || !config.Enabled)
            return Content(string.Empty);

        if (basePrice <= 0)
        {
            var entity = await _productService.GetProductByIdAsync(productId);
            basePrice = entity?.Price ?? 0m;
        }

        var addons = await _bookingService.GetAddonExtrasByConfigIdAsync(config.Id);

        var holdMinutes = _settings.CartHoldMinutes > 0 ? _settings.CartHoldMinutes : 15;
        if (config.BookingType is BookingType.Accommodation or BookingType.Rental)
            holdMinutes = Math.Max(holdMinutes, 15);

        var usesTimeSlots = config.SlotLengthMinutes > 0;
        var defaultDurationMinutes = usesTimeSlots
            ? Math.Max(config.SlotLengthMinutes, config.MinDuration > 0 ? config.MinDuration * 60 : config.SlotLengthMinutes)
            : 1440;

        var showHoldTimer = _settings.EnableCartHoldTimer && config.EnableCartHoldTimer;
        var (holdStatus, remainingSeconds, holdTitle, holdMessage) = showHoldTimer
            ? await ResolveHoldCopyAsync(productId, holdMinutes)
            : ("none", 0, string.Empty, string.Empty);

        var model = new BookingWidgetModel
        {
            ProductId = productId,
            BookingProductConfigId = config.Id,
            BookingTypeId = config.BookingTypeId,
            BookingTypeName = config.BookingType.ToString(),
            MinDuration = config.MinDuration,
            MaxDuration = config.MaxDuration,
            LeadTimeHours = config.LeadTimeHours,
            SlotLengthMinutes = config.SlotLengthMinutes,
            BasePrice = basePrice,
            AvailableQuantity = config.AvailableQuantity > 0 ? config.AvailableQuantity : 1,
            WaitlistEnabled = config.WaitlistEnabled,
            UsesTimeSlots = usesTimeSlots,
            DefaultDurationMinutes = defaultDurationMinutes,
            CartHoldMinutes = holdMinutes,
            ShowHoldTimer = showHoldTimer,
            HoldStatus = holdStatus,
            HoldRemainingSeconds = remainingSeconds,
            HoldTitle = holdTitle,
            HoldMessage = holdMessage,
            AddonExtras = addons.Select(a => new BookingAddonExtraModel
            {
                Id = a.Id,
                Name = a.Name,
                Price = a.Price,
                BillingTypeId = a.BillingTypeId,
                BillingTypeName = a.BillingType.ToString(),
                IsRequired = a.IsRequired
            }).ToList(),
            ReserveActionJsonLd = $"{{\"@context\":\"https://schema.org\",\"@type\":\"ReserveAction\",\"target\":{{\"@type\":\"EntryPoint\",\"urlTemplate\":\"/product/{productId}\"}}}}"
        };

        return View("~/Plugins/NopStation.Plugin.Misc.BookingSystem/Views/Components/BookingWidget/Default.cshtml", model);
    }

    private async Task<(string Status, int RemainingSeconds, string Title, string Message)> ResolveHoldCopyAsync(int productId, int holdMinutes)
    {
        var browseTitle = await LocalizedAsync("NopStation.Plugins.BookingSystem.Product.HoldTitle",
            "Complete payment in time");
        var browseMessage = string.Format(
            await LocalizedAsync("NopStation.Plugins.BookingSystem.Cart.HoldWarning",
                "If you do not place the order and pay within {0} minutes, this booking will be released and someone else can take the slot."),
            holdMinutes);

        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        if (customer == null || store == null)
            return ("none", 0, browseTitle, browseMessage);

        var hold = await _bookingService.GetActiveCartHoldAsync(customer.Id, store.Id, productId, 0);
        if (hold != null)
        {
            var remaining = (int)Math.Max(0, (hold.ExpiresAtUtc - DateTime.UtcNow).TotalSeconds);
            return ("active", remaining,
                await LocalizedAsync("NopStation.Plugins.BookingSystem.Product.HoldActiveTitle", "Your slot is on hold"),
                await LocalizedAsync("NopStation.Plugins.BookingSystem.Product.HoldActive",
                    "Place and pay the order before this timer ends, or the booking will be released."));
        }

        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
        if (cart.Any(i => i.ProductId == productId))
        {
            return ("expired", 0,
                await LocalizedAsync("NopStation.Plugins.BookingSystem.Product.HoldExpiredTitle", "This booking hold has expired"),
                await LocalizedAsync("NopStation.Plugins.BookingSystem.Product.HoldExpired",
                    "The slot was released. Book again to reserve it."));
        }

        return ("none", 0, browseTitle, browseMessage);
    }

    private async Task<string> LocalizedAsync(string key, string fallback)
    {
        var value = await _localizationService.GetResourceAsync(key);
        if (string.IsNullOrWhiteSpace(value) || value.StartsWith("NopStation.Plugins.BookingSystem.", StringComparison.Ordinal))
            return fallback;
        return value;
    }
}
