using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace NopStation.Plugin.Misc.BookingSystem.Areas.Admin.Models;

public record ResourceSearchModel : BaseSearchModel
{
    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Resources.Fields.SearchName")]
    public string SearchName { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Resources.Fields.SearchResourceTypeId")]
    public int SearchResourceTypeId { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Resources.Fields.SearchActiveId")]
    public int SearchActiveId { get; set; }

    public IList<SelectListItem> AvailableResourceTypes { get; set; } = new List<SelectListItem>();
    public IList<SelectListItem> AvailableActiveOptions { get; set; } = new List<SelectListItem>();
}

public record ResourceModel : BaseNopEntityModel
{
    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Resources.Fields.Name")]
    [Required]
    public string Name { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Resources.Fields.ResourceTypeId")]
    public int ResourceTypeId { get; set; }

    public string ResourceTypeName { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Resources.Fields.Capacity")]
    public int Capacity { get; set; } = 1;

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Resources.Fields.ExternalICalUrl")]
    public string ExternalICalUrl { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Resources.Fields.Sku")]
    public string Sku { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Resources.Fields.Location")]
    public string Location { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Resources.Fields.Active")]
    public bool Active { get; set; } = true;

    public IList<SelectListItem> AvailableResourceTypes { get; set; } = new List<SelectListItem>();
}

public record ResourceListModel : BasePagedListModel<ResourceModel>
{
}
