using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace NopStation.Plugin.Misc.BookingSystem.Areas.Admin.Models;

public record WaitlistSearchModel : BaseSearchModel
{
    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Waitlist.Fields.SearchConfigId")]
    public int SearchConfigId { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Waitlist.Fields.SearchStatusId")]
    public int SearchStatusId { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Waitlist.Fields.SearchCustomerId")]
    public int SearchCustomerId { get; set; }

    public IList<SelectListItem> AvailableConfigs { get; set; } = new List<SelectListItem>();
    public IList<SelectListItem> AvailableStatuses { get; set; } = new List<SelectListItem>();
}

public record WaitlistModel : BaseNopEntityModel
{
    public int BookingProductConfigId { get; set; }
    public string ProductName { get; set; }
    public int CustomerId { get; set; }
    public string CustomerEmail { get; set; }
    public DateTime RequestedStartDateTimeUtc { get; set; }
    public string RequestedStartDateTimeText { get; set; }
    public int StatusId { get; set; }
    public string StatusName { get; set; }
    public DateTime? OfferExpiresAtUtc { get; set; }
    public string OfferExpiresAtText { get; set; }
    public string UniqueReservationToken { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public record WaitlistListModel : BasePagedListModel<WaitlistModel>
{
}
