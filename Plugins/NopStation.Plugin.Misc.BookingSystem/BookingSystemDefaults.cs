namespace NopStation.Plugin.Misc.BookingSystem;

/// <summary>
/// Represents plugin constants
/// </summary>
public static class BookingSystemDefaults
{
    /// <summary>Gets the plugin system name (used for NopStation service registration)</summary>
    public static string PluginSystemName => "NopStation.Plugin.Misc.BookingSystem";

    /// <summary>Gets the admin menu system name</summary>
    public static string PluginMenuSystemName => "NopStation.AdminMenu.BookingSystem";

    /// <summary>Gets the table name prefix for plugin entities</summary>
    public static string TableNamePrefix => "NS_Booking_";

    /// <summary>Gets the HMAC reservation/signature token length</summary>
    public static int ReservationTokenLength => 32;

    #region Schedule tasks

    /// <summary>Gets the fully qualified type name of the waitlist processing task</summary>
    public static string WaitlistProcessingTask => "NopStation.Plugin.Misc.BookingSystem.Services.Tasks.WaitlistProcessingTask";

    /// <summary>Gets the fully qualified type name of the unpaid order hold release task</summary>
    public static string UnpaidOrderHoldReleaseTask => "NopStation.Plugin.Misc.BookingSystem.Services.Tasks.UnpaidOrderHoldReleaseTask";

    /// <summary>Gets the fully qualified type name of the iCal sync task</summary>
    public static string ICalSyncTask => "NopStation.Plugin.Misc.BookingSystem.Services.Tasks.ICalSyncTask";

    #endregion

    /// <summary>Generic attribute key storing pending booking selections for the current cart</summary>
    public static string BookingCartSelectionsAttribute => "BookingSystem.CartSelections";

    #region Route names

    /// <summary>
    /// Represents route names
    /// </summary>
    public static class Route
    {
        /// <summary>Configuration page route</summary>
        public static string Configure => "NopStation.Plugin.BookingSystem.Configure";

        /// <summary>Product configs list route</summary>
        public static string ProductConfigs => "NopStation.Plugin.BookingSystem.ProductConfigs";

        /// <summary>Resources list route</summary>
        public static string Resources => "NopStation.Plugin.BookingSystem.Resources";

        /// <summary>Price rules list route</summary>
        public static string PriceRules => "NopStation.Plugin.BookingSystem.PriceRules";

        /// <summary>Addon extras list route</summary>
        public static string AddonExtras => "NopStation.Plugin.BookingSystem.AddonExtras";

        /// <summary>Waitlist management route</summary>
        public static string Waitlist => "NopStation.Plugin.BookingSystem.Waitlist";

        /// <summary>QR scanner route</summary>
        public static string Scan => "NopStation.Plugin.BookingSystem.Scan";

        /// <summary>Calendar matrix dashboard route</summary>
        public static string Calendar => "NopStation.Plugin.BookingSystem.Calendar";

        /// <summary>Customer public booking widget route</summary>
        public static string PublicBooking => "NopStation.Plugin.BookingSystem.PublicBooking";

        /// <summary>Customer claim waitlist slot route</summary>
        public static string ClaimSlot => "NopStation.Plugin.BookingSystem.ClaimSlot";

        /// <summary>Customer my bookings route</summary>
        public static string MyBookings => "NopStation.Plugin.BookingSystem.MyBookings";

        /// <summary>Customer digital pass route</summary>
        public static string DigitalPass => "NopStation.Plugin.BookingSystem.DigitalPass";

        /// <summary>Price calculation API route</summary>
        public static string CalculatePrice => "NopStation.Plugin.BookingSystem.CalculatePrice";

        /// <summary>Join waitlist route</summary>
        public static string JoinWaitlist => "NopStation.Plugin.BookingSystem.JoinWaitlist";
    }

    #endregion
}
