using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace NopStation.Plugin.Misc.BookingSystem.Areas.Admin.Models;

public record PriceRuleSearchModel : BaseSearchModel
{
    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.SearchName")]
    public string SearchName { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.SearchConfigId")]
    public int SearchConfigId { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.SearchActiveId")]
    public int SearchActiveId { get; set; }

    public IList<SelectListItem> AvailableConfigs { get; set; } = new List<SelectListItem>();
    public IList<SelectListItem> AvailableActiveOptions { get; set; } = new List<SelectListItem>();
}

public record PriceRuleModel : BaseNopEntityModel
{
    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.BookingProductConfigId")]
    public int BookingProductConfigId { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.Name")]
    [Required]
    public string Name { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.RuleTypeId")]
    public int RuleTypeId { get; set; }

    public string RuleTypeName { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.Value")]
    public decimal Value { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.MinDuration")]
    public int MinDuration { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.DayOfWeek")]
    public int? DayOfWeek { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.DisplayOrder")]
    public int DisplayOrder { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.Active")]
    public bool Active { get; set; } = true;

    public DateTime? SeasonStartUtc { get; set; }
    public DateTime? SeasonEndUtc { get; set; }

    public IList<SelectListItem> AvailableConfigs { get; set; } = new List<SelectListItem>();
    public IList<SelectListItem> AvailableRuleTypes { get; set; } = new List<SelectListItem>();
}

public record PriceRuleListModel : BasePagedListModel<PriceRuleModel>
{
}
