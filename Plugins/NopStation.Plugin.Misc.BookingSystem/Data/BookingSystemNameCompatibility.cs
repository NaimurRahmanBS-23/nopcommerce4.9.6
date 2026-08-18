using Nop.Data.Mapping;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Data;

/// <summary>
/// Plugin table/column naming compatibility (NS_ prefix)
/// </summary>
public class BookingSystemNameCompatibility : INameCompatibility
{
    #region Properties

    public Dictionary<Type, string> TableNames => new()
    {
        { typeof(BookingProductConfig), "NS_Booking_ProductConfig" },
        { typeof(BookingResource), "NS_Booking_Resource" },
        { typeof(BookingResourceMapping), "NS_Booking_ResourceMapping" },
        { typeof(ResourceSchedule), "NS_Booking_ResourceSchedule" },
        { typeof(BookingPriceRule), "NS_Booking_PriceRule" },
        { typeof(BookingAddonExtra), "NS_Booking_AddonExtra" },
        { typeof(BookingWaitlistEntry), "NS_Booking_WaitlistEntry" },
        { typeof(BookingOrderItemDetails), "NS_Booking_OrderItemDetails" },
        { typeof(QRCodePass), "NS_Booking_QRCodePass" },
        { typeof(ScanLog), "NS_Booking_ScanLog" },
        { typeof(BookingCartHold), "NS_Booking_CartHold" },
        { typeof(BookingSchedulePreset), "NS_Booking_SchedulePreset" },
        { typeof(BookingScheduleHour), "NS_Booking_ScheduleHour" }
    };

    public Dictionary<(Type, string), string> ColumnName => new();

    #endregion
}
