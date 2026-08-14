using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Services.Events;
using Nop.Services.Localization;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Models;
using Nop.Web.Models.ShoppingCart;
using NopStation.Plugin.Misc.BookingSystem.Services;

namespace NopStation.Plugin.Misc.BookingSystem.Infrastructure;

/// <summary>
/// Blocks checkout when a booking hold has expired, and attaches a per-item expiry timer on the cart.
/// </summary>
public class BookingCartValidationConsumer :
    IConsumer<GetShoppingCartItemWarningsEvent>,
    IConsumer<ModelPreparedEvent<BaseNopModel>>
{
    public const string ExpiredWarningResource = "NopStation.Plugins.BookingSystem.Cart.HoldExpired";

    private readonly IBookingService _bookingService;
    private readonly ILocalizationService _localizationService;
    private readonly IWorkContext _workContext;
    private readonly IStoreContext _storeContext;
    private readonly BookingSystemSettings _settings;

    public BookingCartValidationConsumer(
        IBookingService bookingService,
        ILocalizationService localizationService,
        IWorkContext workContext,
        IStoreContext storeContext,
        BookingSystemSettings settings)
    {
        _bookingService = bookingService;
        _localizationService = localizationService;
        _workContext = workContext;
        _storeContext = storeContext;
        _settings = settings;
    }

    public async Task HandleEventAsync(GetShoppingCartItemWarningsEvent eventMessage)
    {
        if (eventMessage?.Product == null || eventMessage.Customer == null)
            return;

        if (eventMessage.ShoppingCartType != ShoppingCartType.ShoppingCart)
            return;

        // New add-to-cart has no hold yet — only validate existing cart lines.
        if (eventMessage.ShoppingCartItemId <= 0)
            return;

        var config = await _bookingService.GetBookingProductConfigByProductIdAsync(eventMessage.Product.Id);
        if (config is not { Enabled: true })
            return;

        if (!_settings.EnableCartHoldTimer || !config.EnableCartHoldTimer)
            return;

        var hold = await _bookingService.GetActiveCartHoldAsync(
            eventMessage.Customer.Id,
            eventMessage.StoreId,
            eventMessage.Product.Id,
            eventMessage.ShoppingCartItemId);

        if (hold != null)
            return;

        eventMessage.Warnings.Add(await GetExpiredPlainAsync());
    }

    public async Task HandleEventAsync(ModelPreparedEvent<BaseNopModel> eventMessage)
    {
        if (eventMessage.Model is not ShoppingCartModel cartModel || cartModel.Items.Count == 0)
            return;

        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        if (customer == null || store == null)
            return;

        var expiredPlain = await GetExpiredPlainAsync();
        var anyExpired = false;

        foreach (var item in cartModel.Items)
        {
            var config = await _bookingService.GetBookingProductConfigByProductIdAsync(item.ProductId);
            if (config is not { Enabled: true })
                continue;

            if (!_settings.EnableCartHoldTimer || !config.EnableCartHoldTimer)
                continue;

            var hold = await _bookingService.GetActiveCartHoldAsync(customer.Id, store.Id, item.ProductId, item.Id);
            if (hold != null)
                continue;

            anyExpired = true;

            // Keep checkout blocked via GetShoppingCartItemWarningsEvent, but don't render a second
            // "expired / book again" line — the cart-row timer pill is the only visible copy.
            for (var i = item.Warnings.Count - 1; i >= 0; i--)
            {
                var warning = item.Warnings[i];
                if (string.Equals(warning, expiredPlain, StringComparison.Ordinal)
                    || warning.Contains("expired", StringComparison.OrdinalIgnoreCase)
                    || warning.Contains("Book again", StringComparison.OrdinalIgnoreCase))
                    item.Warnings.RemoveAt(i);
            }
        }

        if (anyExpired)
            cartModel.HideCheckoutButton = true;
    }

    private async Task<string> GetExpiredPlainAsync() =>
        await GetResourceAsync(ExpiredWarningResource,
            "This booking has expired and the slot was released. Please book again.");

    private async Task<string> GetResourceAsync(string key, string fallback)
    {
        var value = await _localizationService.GetResourceAsync(key);
        if (string.IsNullOrWhiteSpace(value) || value.StartsWith("NopStation.Plugins.BookingSystem.", StringComparison.Ordinal))
            return fallback;
        return value;
    }
}
