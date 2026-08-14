using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace NopStation.Plugin.Misc.BookingSystem.Areas.Admin.Models;

/// <summary>
/// Model for admin configuration page
/// </summary>
public record ConfigurationModel : BaseNopModel
{
    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.EnablePlugin")]
    public bool EnablePlugin { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.UnpaidOrderHoldMinutes")]
    public int UnpaidOrderHoldMinutes { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.CartHoldMinutes")]
    public int CartHoldMinutes { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.EnableCartHoldTimer")]
    public bool EnableCartHoldTimer { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.ShowBookedTimeSlots")]
    public bool ShowBookedTimeSlots { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.EnableCustomerSelfReschedule")]
    public bool EnableCustomerSelfReschedule { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.RescheduleCutoffHours")]
    public int RescheduleCutoffHours { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.EnableWaitlist")]
    public bool EnableWaitlist { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.MaxWaitlistEntriesPerSlot")]
    public int MaxWaitlistEntriesPerSlot { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.WaitlistNotificationTimeoutMinutes")]
    public int WaitlistNotificationTimeoutMinutes { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.AutoPromoteOnCancellation")]
    public bool AutoPromoteOnCancellation { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.QRCodeSecretKey")]
    public string QRCodeSecretKey { get; set; }

    [NopResourceDisplayName("NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.AllowedScannerRoles")]
    public string AllowedScannerRoles { get; set; }
}
