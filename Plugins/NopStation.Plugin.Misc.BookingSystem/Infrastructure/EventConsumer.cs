using Nop.Services.Events;
using Nop.Services.Localization;
using Nop.Services.Security;
using Nop.Web.Framework.Menu;
using NopStation.Plugin.Misc.Core.Helpers;
using NopStation.Plugin.Misc.Core.Infrastructure;

namespace NopStation.Plugin.Misc.BookingSystem.Infrastructure;

/// <summary>
/// Registers Booking System admin menu items under Nop Station → Plugins
/// </summary>
public class EventConsumer : IConsumer<AdminMenuEvent>
{
    private readonly ILocalizationService _localizationService;
    private readonly IPermissionService _permissionService;

    public EventConsumer(
        ILocalizationService localizationService,
        IPermissionService permissionService)
    {
        _localizationService = localizationService;
        _permissionService = permissionService;
    }

    public async Task HandleEventAsync(AdminMenuEvent createdEvent)
    {
        var canManage = await _permissionService.AuthorizeAsync(BookingSystemPermissionProvider.MANAGE_BOOKING_SYSTEM);
        var canScan = await _permissionService.AuthorizeAsync(BookingSystemPermissionProvider.USE_QR_SCANNER);

        if (!canManage && !canScan)
            return;

        var menu = new NopStationAdminMenuItem
        {
            Visible = true,
            IconClass = "fas fa-calendar-check",
            SystemName = BookingSystemDefaults.PluginMenuSystemName,
            Title = await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.Menu.BookingSystem")
        };

        if (canManage)
        {
            menu.ChildNodes.Add(new AdminMenuItem
            {
                Visible = true,
                IconClass = "far fa-dot-circle",
                Url = "~/Admin/BookingSystem/Configure",
                SystemName = "BookingSystem.Configure",
                Title = await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.Menu.Configuration")
            });

            menu.ChildNodes.Add(new AdminMenuItem
            {
                Visible = true,
                IconClass = "far fa-dot-circle",
                Url = "~/Admin/BookingSystem/ProductConfigs",
                SystemName = "BookingSystem.ProductConfigs",
                Title = await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.Menu.ProductConfigs")
            });

            menu.ChildNodes.Add(new AdminMenuItem
            {
                Visible = true,
                IconClass = "far fa-dot-circle",
                Url = "~/Admin/BookingSystem/SchedulePresets",
                SystemName = "BookingSystem.SchedulePresets",
                Title = await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.Menu.SchedulePresets")
            });

            menu.ChildNodes.Add(new AdminMenuItem
            {
                Visible = true,
                IconClass = "far fa-dot-circle",
                Url = "~/Admin/BookingSystem/Resources",
                SystemName = "BookingSystem.Resources",
                Title = await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.Menu.Resources")
            });

            menu.ChildNodes.Add(new AdminMenuItem
            {
                Visible = true,
                IconClass = "far fa-dot-circle",
                Url = "~/Admin/BookingSystem/PriceRules",
                SystemName = "BookingSystem.PriceRules",
                Title = await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.Menu.PriceRules")
            });

            menu.ChildNodes.Add(new AdminMenuItem
            {
                Visible = true,
                IconClass = "far fa-dot-circle",
                Url = "~/Admin/BookingSystem/AddonExtras",
                SystemName = "BookingSystem.AddonExtras",
                Title = await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.Menu.AddonExtras")
            });

            menu.ChildNodes.Add(new AdminMenuItem
            {
                Visible = true,
                IconClass = "far fa-dot-circle",
                Url = "~/Admin/BookingSystem/Waitlist",
                SystemName = "BookingSystem.Waitlist",
                Title = await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.Menu.Waitlist")
            });

            menu.ChildNodes.Add(new AdminMenuItem
            {
                Visible = true,
                IconClass = "far fa-dot-circle",
                Url = "~/Admin/BookingSystem/Bookings",
                SystemName = "BookingSystem.Bookings",
                Title = await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.Menu.Bookings")
            });

            menu.ChildNodes.Add(new AdminMenuItem
            {
                Visible = true,
                IconClass = "far fa-dot-circle",
                Url = "~/Admin/BookingSystem/Calendar",
                SystemName = "BookingSystem.Calendar",
                Title = await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.Menu.Calendar")
            });
        }

        if (canManage || canScan)
        {
            menu.ChildNodes.Add(new AdminMenuItem
            {
                Visible = true,
                IconClass = "far fa-dot-circle",
                Url = "~/Admin/BookingSystem/Scan",
                SystemName = "BookingSystem.Scan",
                Title = await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.Menu.Scan")
            });
        }

        if (menu.ChildNodes.Any())
            createdEvent.PluginChildNodes.Add(menu);
    }
}
