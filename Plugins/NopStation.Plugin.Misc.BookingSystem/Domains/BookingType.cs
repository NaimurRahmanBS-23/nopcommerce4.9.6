namespace NopStation.Plugin.Misc.BookingSystem.Domains;

/// <summary>
/// Represents the kind of bookable product
/// </summary>
public enum BookingType
{
    /// <summary>Rental / equipment hire (e.g. e-bike, camera kit)</summary>
    Rental = 1,

    /// <summary>Appointment / service (e.g. salon, doctor)</summary>
    Appointment = 2,

    /// <summary>Accommodation / stay (e.g. hotel room)</summary>
    Accommodation = 3,

    /// <summary>Event / ticketed experience</summary>
    Event = 4
}

/// <summary>
/// Represents the kind of bookable resource (asset, space or staff)
/// </summary>
public enum ResourceType
{
    /// <summary>Physical equipment (e.g. E-Bike Alpha, Camera Kit #1)</summary>
    Equipment = 1,

    /// <summary>A bookable space (e.g. Room 101, court)</summary>
    Space = 2,

    /// <summary>Human staff / service provider (e.g. Dr. Smith)</summary>
    Staff = 3
}

/// <summary>
/// Represents the lifecycle state of a waitlist entry
/// </summary>
public enum WaitlistEntryStatus
{
    /// <summary>Waiting in the queue for a slot to open</summary>
    Waiting = 1,

    /// <summary>Notified a slot opened; waiting for the customer to claim within the offer window</summary>
    Notified = 2,

    /// <summary>Customer claimed the offered slot and completed checkout</summary>
    Claimed = 3,

    /// <summary>Offer window elapsed with no claim; the next person is promoted</summary>
    Expired = 4,

    /// <summary>Customer (or admin) removed the entry</summary>
    Cancelled = 5
}

/// <summary>
/// Represents the state of a digital QR pass
/// </summary>
public enum PassStatus
{
    /// <summary>Pass is valid and ready to be used for check-in</summary>
    Active = 1,

    /// <summary>Pass has been fully consumed (check-in and return completed)</summary>
    Used = 2,

    /// <summary>Pass is no longer valid (e.g. past the booking end time)</summary>
    Expired = 3,

    /// <summary>Pass was administratively revoked</summary>
    Revoked = 4
}

/// <summary>
/// Represents the action recorded by a QR scan
/// </summary>
public enum ScanAction
{
    /// <summary>Customer checked in / picked up the booking (scan 1)</summary>
    CheckIn = 1,

    /// <summary>Customer checked out before the booking was completed</summary>
    CheckOut = 2,

    /// <summary>Customer returned the booking / completed (scan 2)</summary>
    Return = 3,

    /// <summary>The scanned code failed HMAC or state validation</summary>
    ValidationFailed = 4
}

/// <summary>
/// Represents the operational state of a confirmed booking
/// </summary>
public enum BookingStatus
{
    /// <summary>Booking created (e.g. via reservation token) but not yet confirmed by a paid order</summary>
    Pending = 1,

    /// <summary>Booking confirmed by a completed (paid) order</summary>
    Confirmed = 2,

    /// <summary>Customer checked in / picked up via QR scan</summary>
    PickedUp = 3,

    /// <summary>Booking returned / completed via a second QR scan</summary>
    Returned = 4,

    /// <summary>Booking cancelled (frees the slot and may promote a waitlisted customer)</summary>
    Cancelled = 5,

    /// <summary>Customer never showed up</summary>
    NoShow = 6
}

/// <summary>
/// Represents the kind of dynamic-pricing adjustment a rule applies
/// </summary>
public enum PriceRuleType
{
    /// <summary>A percentage surcharge applied to the base price (e.g. weekend +20%)</summary>
    SurchargePercent = 1,

    /// <summary>A fixed amount surcharge applied to the base price</summary>
    SurchargeAmount = 2,

    /// <summary>A percentage discount (e.g. 7+ days = 20% off)</summary>
    DiscountPercent = 3,

    /// <summary>A fixed amount discount</summary>
    DiscountAmount = 4,

    /// <summary>A refundable security/deposit fee added to the order</summary>
    SecurityDeposit = 5
}
