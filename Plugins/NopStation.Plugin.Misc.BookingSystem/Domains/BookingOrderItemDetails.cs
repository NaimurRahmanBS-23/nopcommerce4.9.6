using Nop.Core;

namespace NopStation.Plugin.Misc.BookingSystem.Domains;

/// <summary>
/// Represents the booking metadata attached to an order item (the booked window, resource and status)
/// </summary>
public class BookingOrderItemDetails : BaseEntity
{
    /// <summary>Gets or sets the order item identifier this booking belongs to</summary>
    public int OrderItemId { get; set; }

    /// <summary>Gets or sets the booking product configuration identifier</summary>
    public int BookingProductConfigId { get; set; }

    /// <summary>Gets or sets the resource identifier assigned to fulfil the booking</summary>
    public int? ResourceId { get; set; }

    /// <summary>Gets or sets the booking start date/time (UTC)</summary>
    public DateTime StartDateTimeUtc { get; set; }

    /// <summary>Gets or sets the booking end date/time (UTC)</summary>
    public DateTime EndDateTimeUtc { get; set; }

    /// <summary>Gets or sets the booking status identifier</summary>
    public int BookingStatusId { get; set; }

    /// <summary>Gets or sets the booking status</summary>
    public BookingStatus BookingStatus
    {
        get => (BookingStatus)BookingStatusId;
        set => BookingStatusId = (int)value;
    }

    /// <summary>Gets or sets the unique reservation token used to lock the slot (links a waitlist claim to the order)</summary>
    public string ReservationToken { get; set; }

    /// <summary>Gets or sets additional attendee/booking data serialized as JSON</summary>
    public string AttendeeDataJson { get; set; }
}
