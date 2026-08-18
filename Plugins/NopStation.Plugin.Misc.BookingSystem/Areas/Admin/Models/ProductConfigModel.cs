using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace NopStation.Plugin.Misc.BookingSystem.Areas.Admin.Models;

public record ProductConfigSearchModel : BaseSearchModel
{
    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SearchProductName")]
    public string SearchProductName { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SearchBookingTypeId")]
    public int SearchBookingTypeId { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SearchEnabledId")]
    public int SearchEnabledId { get; set; }

    public IList<SelectListItem> AvailableBookingTypes { get; set; } = new List<SelectListItem>();
    public IList<SelectListItem> AvailableEnabledOptions { get; set; } = new List<SelectListItem>();
}

public record ProductConfigModel : BaseNopEntityModel
{
    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.ProductId")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a product")]
    public int ProductId { get; set; }

    public string ProductName { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.BookingTypeId")]
    public int BookingTypeId { get; set; }

    public string BookingTypeName { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.MinDuration")]
    public int MinDuration { get; set; } = 1;

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.MaxDuration")]
    public int MaxDuration { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.LeadTimeHours")]
    public int LeadTimeHours { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.BufferTimeMinutes")]
    public int BufferTimeMinutes { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SlotLengthMinutes")]
    public int SlotLengthMinutes { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.AvailableQuantity")]
    public int AvailableQuantity { get; set; } = 1;

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.WaitlistEnabled")]
    public bool WaitlistEnabled { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.QRCodePassEnabled")]
    public bool QRCodePassEnabled { get; set; } = true;

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.EnableCartHoldTimer")]
    public bool EnableCartHoldTimer { get; set; } = true;

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.Enabled")]
    public bool Enabled { get; set; } = true;

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.PrepareProductForCheckout")]
    public bool PrepareProductForCheckout { get; set; } = true;

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SelectedResourceId")]
    public int SelectedResourceId { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.CopySchedulePresetId")]
    public int CopySchedulePresetId { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.CopyScheduleResourceId")]
    public int CopyScheduleResourceId { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.WeeklyHours")]
    public IList<WeeklyScheduleRowModel> WeeklyHours { get; set; } = new List<WeeklyScheduleRowModel>();

    public string MappedResourceNames { get; set; }

    public IList<SelectListItem> AvailableBookingTypes { get; set; } = new List<SelectListItem>();
    public IList<SelectListItem> AvailableResources { get; set; } = new List<SelectListItem>();
    public IList<SelectListItem> AvailableSchedulePresets { get; set; } = new List<SelectListItem>();
}

public record ProductConfigListModel : BasePagedListModel<ProductConfigModel>
{
}

public record BookingProductSelectSearchModel : BaseSearchModel
{
    [NopResourceDisplayName("Admin.Catalog.Products.List.SearchProductName")]
    public string SearchProductName { get; set; }

    public int SelectedProductId { get; set; }
}

public record BookingProductSelectModel : BaseNopEntityModel
{
    public string Name { get; set; }

    public bool Published { get; set; }
}

public record BookingProductSelectListModel : BasePagedListModel<BookingProductSelectModel>
{
}
