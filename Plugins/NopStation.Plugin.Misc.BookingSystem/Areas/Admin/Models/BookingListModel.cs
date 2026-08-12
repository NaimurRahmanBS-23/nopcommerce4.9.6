using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace NopStation.Plugin.Misc.BookingSystem.Areas.Admin.Models;

public record BookingSearchModel : BaseSearchModel
{
    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Bookings.Fields.SearchProductName")]
    public string SearchProductName { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Bookings.Fields.SearchStatusId")]
    public int SearchStatusId { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Bookings.Fields.SearchBookingTypeId")]
    public int SearchBookingTypeId { get; set; }

    public IList<SelectListItem> AvailableStatuses { get; set; } = new List<SelectListItem>();
    public IList<SelectListItem> AvailableBookingTypes { get; set; } = new List<SelectListItem>();
}

public record AdminBookingModel : BaseNopEntityModel
{
    public int OrderId { get; set; }
    public int OrderItemId { get; set; }
    public string ProductName { get; set; }
    public string CustomerEmail { get; set; }
    public string BookingTypeName { get; set; }
    public string StartDate { get; set; }
    public string EndDate { get; set; }
    public string Status { get; set; }
    public int BookingStatusId { get; set; }
}

public record BookingListModel : BasePagedListModel<AdminBookingModel>
{
}
