using Nop.Core.Domain.Customers;
using Nop.Services.Security;

namespace NopStation.Plugin.Misc.BookingSystem;

/// <summary>
/// Provides the permission constants for the booking system
/// </summary>
public class BookingSystemPermissionProvider
{
    /// <summary>Permission to manage the booking system (admin)</summary>
    public const string MANAGE_BOOKING_SYSTEM = "ManageBookingSystem";

    /// <summary>Permission to use the QR scanner / check-in operations</summary>
    public const string USE_QR_SCANNER = "UseBookingSystemQRScanner";
}

/// <summary>
/// Registers booking system permissions on install/uninstall
/// </summary>
public class BookingSystemPermissionConfigManager : IPermissionConfigManager
{
    public IList<PermissionConfig> AllConfigs => new List<PermissionConfig>
    {
        new PermissionConfig(
            "NopStation Booking System. Manage permission",
            BookingSystemPermissionProvider.MANAGE_BOOKING_SYSTEM,
            "NopStation",
            NopCustomerDefaults.AdministratorsRoleName),
        new PermissionConfig(
            "NopStation Booking System. Use QR scanner permission",
            BookingSystemPermissionProvider.USE_QR_SCANNER,
            "NopStation",
            NopCustomerDefaults.AdministratorsRoleName)
    };
}
