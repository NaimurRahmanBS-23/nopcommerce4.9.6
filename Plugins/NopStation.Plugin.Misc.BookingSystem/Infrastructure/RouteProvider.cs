using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework.Mvc.Routing;

namespace NopStation.Plugin.Misc.BookingSystem.Infrastructure;

/// <summary>
/// Represents route provider for booking system endpoints
/// </summary>
public class RouteProvider : IRouteProvider
{
    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        // Admin routes — single pattern so list/create/edit/delete/ajax actions all resolve under BookingSystem
        endpointRouteBuilder.MapControllerRoute(
            name: "NopStation.Plugin.Misc.BookingSystem.Admin",
            pattern: "Admin/BookingSystem/{action=Configure}/{id?}",
            defaults: new { controller = "BookingSystemAdmin", area = "Admin" });

        // Public routes
        endpointRouteBuilder.MapControllerRoute(
            name: BookingSystemDefaults.Route.PublicBooking,
            pattern: "booking/availability",
            defaults: new { controller = "BookingPublic", action = "GetAvailability" });

        endpointRouteBuilder.MapControllerRoute(
            name: BookingSystemDefaults.Route.ClaimSlot,
            pattern: "booking/claim-slot",
            defaults: new { controller = "BookingPublic", action = "ClaimSlot" });

        endpointRouteBuilder.MapControllerRoute(
            name: BookingSystemDefaults.Route.MyBookings,
            pattern: "booking/my-bookings",
            defaults: new { controller = "BookingPublic", action = "MyBookings" });

        endpointRouteBuilder.MapControllerRoute(
            name: BookingSystemDefaults.Route.DigitalPass,
            pattern: "booking/pass/{guid}",
            defaults: new { controller = "BookingPublic", action = "DigitalPass" });

        endpointRouteBuilder.MapControllerRoute(
            name: BookingSystemDefaults.Route.CalculatePrice,
            pattern: "booking/CalculatePrice",
            defaults: new { controller = "BookingPublic", action = "CalculatePrice" });

        endpointRouteBuilder.MapControllerRoute(
            name: BookingSystemDefaults.Route.JoinWaitlist,
            pattern: "booking/JoinWaitlist",
            defaults: new { controller = "BookingPublic", action = "JoinWaitlist" });

        endpointRouteBuilder.MapControllerRoute(
            name: "NopStation.Plugin.BookingSystem.AddToCart",
            pattern: "booking/AddToCart",
            defaults: new { controller = "BookingPublic", action = "AddToCart" });

        endpointRouteBuilder.MapControllerRoute(
            name: "NopStation.Plugin.BookingSystem.MonthAvailability",
            pattern: "booking/month-availability",
            defaults: new { controller = "BookingPublic", action = "GetMonthAvailability" });

        endpointRouteBuilder.MapControllerRoute(
            name: "NopStation.Plugin.BookingSystem.Reschedule",
            pattern: "booking/Reschedule",
            defaults: new { controller = "BookingPublic", action = "Reschedule" });

        endpointRouteBuilder.MapControllerRoute(
            name: "NopStation.Plugin.BookingSystem.Cancel",
            pattern: "booking/Cancel",
            defaults: new { controller = "BookingPublic", action = "CancelBooking" });
    }

    public int Priority => 10;
}
