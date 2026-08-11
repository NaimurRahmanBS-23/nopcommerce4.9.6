using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace NopStation.Plugin.Misc.BookingSystem.Areas.Admin.Models;

public record AddonExtraSearchModel : BaseSearchModel
{
    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.AddonExtras.Fields.SearchName")]
    public string SearchName { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.AddonExtras.Fields.SearchConfigId")]
    public int SearchConfigId { get; set; }

    public IList<SelectListItem> AvailableConfigs { get; set; } = new List<SelectListItem>();
}

public record AddonExtraModel : BaseNopEntityModel
{
    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.AddonExtras.Fields.BookingProductConfigId")]
    public int BookingProductConfigId { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.AddonExtras.Fields.Name")]
    [Required]
    public string Name { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.AddonExtras.Fields.Price")]
    public decimal Price { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.AddonExtras.Fields.BillingTypeId")]
    public int BillingTypeId { get; set; }

    public string BillingTypeName { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.AddonExtras.Fields.IsRequired")]
    public bool IsRequired { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.AddonExtras.Fields.DisplayOrder")]
    public int DisplayOrder { get; set; }

    public IList<SelectListItem> AvailableConfigs { get; set; } = new List<SelectListItem>();
    public IList<SelectListItem> AvailableBillingTypes { get; set; } = new List<SelectListItem>();
}

public record AddonExtraListModel : BasePagedListModel<AddonExtraModel>
{
}
