using System.ComponentModel.DataAnnotations;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace NopStation.Plugin.Misc.BookingSystem.Areas.Admin.Models;

public record SchedulePresetSearchModel : BaseSearchModel
{
}

public record SchedulePresetModel : BaseNopEntityModel
{
    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.SchedulePresets.Fields.Name")]
    [Required]
    public string Name { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.SchedulePresets.Fields.DisplayOrder")]
    public int DisplayOrder { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.SchedulePresets.Fields.WeeklyHours")]
    public IList<WeeklyScheduleRowModel> WeeklyHours { get; set; } = new List<WeeklyScheduleRowModel>();
}

public record SchedulePresetListModel : BasePagedListModel<SchedulePresetModel>
{
}
