using Nop.Core;

namespace NopStation.Plugin.Misc.BookingSystem.Domains;

/// <summary>
/// Represents a customer's place in the smart waitlist queue for a fully-booked slot
/// </summary>
public class BookingWaitlistEntry : BaseEntity
{
    /// <summary>Gets or sets the booking product configuration identifier this entry belongs to</summary>
    public int BookingProductConfigId { get; set; }

    /// <summary>Gets or sets the customer identifier (0 for anonymous/guest signups tracked by email)</summary>
    public int CustomerId { get; set; }

    /// <summary>Gets or sets the contact email for an anonymous signup</summary>
    public string Email { get; set; }

    /// <summary>Gets or sets the contact name for an anonymous signup</summary>
    public string FullName { get; set; }

    /// <summary>Gets or sets the contact phone for an anonymous signup</summary>
    public string Phone { get; set; }

    /// <summary>Gets or sets the requested booking start date/time (UTC)</summary>
    public DateTime RequestedStartDateTimeUtc { get; set; }

    /// <summary>Gets or sets the requested booking end date/time (UTC)</summary>
    public DateTime RequestedEndDateTimeUtc { get; set; }

    /// <summary>Gets or sets the queue position (1 = front of the queue)</summary>
    public int QueuePosition { get; set; }

    /// <summary>Gets or sets the entry status identifier</summary>
    public int StatusId { get; set; }

    /// <summary>Gets or sets the entry status</summary>
    public WaitlistEntryStatus Status
    {
        get => (WaitlistEntryStatus)StatusId;
        set => StatusId = (int)value;
    }

    /// <summary>Gets or sets the date/time (UTC) the customer was notified a slot opened</summary>
    public DateTime? NotifiedAtUtc { get; set; }

    /// <summary>Gets or sets the date/time (UTC) the reservation offer expires</summary>
    public DateTime? OfferExpiresAtUtc { get; set; }

    /// <summary>Gets or sets the unique, one-time reservation token used to lock a slot for the customer at checkout</summary>
    public string UniqueReservationToken { get; set; }

    /// <summary>Gets or sets the date/time (UTC) the entry was created</summary>
    public DateTime CreatedOnUtc { get; set; }
}
