using Microsoft.AspNetCore.Mvc;
using Nop.Core.Domain.Catalog;
using Nop.Services.Catalog;
using Nop.Web.Framework.Components;
using Nop.Web.Models.Catalog;
using NopStation.Plugin.Misc.BookingSystem.Models;
using NopStation.Plugin.Misc.BookingSystem.Services;

namespace NopStation.Plugin.Misc.BookingSystem.Components;

public class BookingWidgetViewComponent : NopViewComponent
{
    private readonly IBookingService _bookingService;
    private readonly IProductService _productService;

    public BookingWidgetViewComponent(IBookingService bookingService, IProductService productService)
    {
        _bookingService = bookingService;
        _productService = productService;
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

        var usesTimeSlots = config.SlotLengthMinutes > 0;
        var defaultDurationMinutes = usesTimeSlots
            ? Math.Max(config.SlotLengthMinutes, config.MinDuration > 0 ? config.MinDuration * 60 : config.SlotLengthMinutes)
            : 1440;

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
            WaitlistEnabled = config.WaitlistEnabled,
            UsesTimeSlots = usesTimeSlots,
            DefaultDurationMinutes = defaultDurationMinutes,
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
}
