using Nop.Core.Configuration;

namespace NopStation.Plugin.Misc.BookingSystem;

/// <summary>
/// Represents plugin settings (global operation, waitlist and QR scanner configuration)
/// </summary>
public class BookingSystemSettings : ISettings
{
    #region Global operation settings

    /// <summary>Gets or sets a value indicating whether the plugin is enabled</summary>
    public bool EnablePlugin { get; set; } = true;

    /// <summary>Gets or sets the default admin view mode (0 = Grid, 1 = Calendar Matrix, 2 = List)</summary>
    public int DefaultViewModeId { get; set; }

    /// <summary>Gets or sets how many minutes a held slot is kept before being released if the order is unpaid (default 30)</summary>
    public int UnpaidOrderHoldMinutes { get; set; } = 30;

    /// <summary>Gets or sets how many minutes a cart hold blocks inventory before it is released if checkout is not completed</summary>
    public int CartHoldMinutes { get; set; } = 15;

    /// <summary>When false, no product shows a cart hold timer or reserves inventory until the order is placed</summary>
    public bool EnableCartHoldTimer { get; set; } = true;

    /// <summary>
    /// When true, fully booked times still appear on the picker marked as Booked.
    /// When false, booked times are hidden and only open times are listed.
    /// </summary>
    public bool ShowBookedTimeSlots { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether customers may self-reschedule from their account</summary>
    public bool EnableCustomerSelfReschedule { get; set; } = true;

    /// <summary>Gets or sets the number of hours before the booking start when rescheduling is locked</summary>
    public int RescheduleCutoffHours { get; set; } = 24;

    #endregion

    #region Smart waitlist settings

    /// <summary>Gets or sets a value indicating whether the waitlist system is enabled site-wide</summary>
    public bool EnableWaitlist { get; set; } = true;

    /// <summary>Gets or sets the maximum queue capacity per slot/date</summary>
    public int MaxWaitlistEntriesPerSlot { get; set; } = 5;

    /// <summary>Gets or sets the minutes a notified customer has to claim a slot before the next person is promoted</summary>
    public int WaitlistNotificationTimeoutMinutes { get; set; } = 15;

    /// <summary>Gets or sets a value indicating whether to auto-promote the next waitlisted customer on cancellation</summary>
    public bool AutoPromoteOnCancellation { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether a small hold deposit is required to join the waitlist</summary>
    public bool RequireWaitlistDeposit { get; set; }

    #endregion

    #region QR code / digital pass settings

    /// <summary>Gets or sets the HMAC signing key used to generate tamper-proof QR codes</summary>
    public string QRCodeSecretKey { get; set; } = "NopStation.BookingSystem.DefaultSecret";

    /// <summary>Gets or sets the pass types to generate (comma separated: PDF, WebPass, AppleWallet)</summary>
    public string GeneratePassTypes { get; set; } = "WebPass";

    /// <summary>Gets or sets the comma-separated list of customer role names allowed to use the scanner</summary>
    public string AllowedScannerRoles { get; set; } = "Administrators";

    /// <summary>Gets or sets a value indicating whether scanning should automatically transition booking status</summary>
    public bool AutoUpdateStatusOnScan { get; set; } = true;

    #endregion
}
