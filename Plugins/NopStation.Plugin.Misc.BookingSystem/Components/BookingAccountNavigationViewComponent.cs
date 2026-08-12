using Microsoft.AspNetCore.Mvc;
using Nop.Web.Framework.Components;
using Nop.Web.Framework.Infrastructure;

namespace NopStation.Plugin.Misc.BookingSystem.Components;

public class BookingAccountNavigationViewComponent : NopViewComponent
{
    public IViewComponentResult Invoke(string widgetZone, object additionalData)
    {
        if (!string.Equals(widgetZone, PublicWidgetZones.AccountNavigationAfter, StringComparison.OrdinalIgnoreCase))
            return Content(string.Empty);

        return View("~/Plugins/NopStation.Plugin.Misc.BookingSystem/Views/Components/AccountNavigation/Default.cshtml");
    }
}
