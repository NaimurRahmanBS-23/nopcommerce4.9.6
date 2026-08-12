using Nop.Web.Framework.Models;

namespace NopStation.Plugin.Misc.BookingSystem.Areas.Admin.Models;

public record CalendarMatrixModel : BaseNopModel
{
    public List<CalendarEventItemModel> Events { get; set; } = new();
    public List<ResourceModel> Resources { get; set; } = new();
}

public record CalendarEventItemModel
{
    public int Id { get; set; }
    public string Title { get; set; }
    public string ProductName { get; set; }
    public string Start { get; set; }
    public string End { get; set; }
    public int? ResourceId { get; set; }
    public string ResourceName { get; set; }
    public string Status { get; set; }
    public string Url { get; set; }
    public string Color { get; set; }
    public int BookingTypeId { get; set; }
    public string BookingTypeName { get; set; }
    public string CustomerEmail { get; set; }
    public bool UsesTimeSlots { get; set; }
}
