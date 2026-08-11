using Nop.Core;

namespace NopStation.Plugin.Misc.BookingSystem.Domains;

/// <summary>
/// Represents a tamper-proof digital QR pass issued for a booked order item
/// </summary>
public class QRCodePass : BaseEntity
{
    /// <summary>Gets or sets the booking order item details identifier this pass belongs to</summary>
    public int BookingOrderItemDetailsId { get; set; }

    /// <summary>Gets or sets the unique, public pass identifier embedded in the QR payload</summary>
    public string PassGuid { get; set; }

    /// <summary>Gets or sets the HMAC signature that makes the QR payload tamper-proof</summary>
    public string EncryptedSignature { get; set; }

    /// <summary>Gets or sets the date/time (UTC) the pass was issued</summary>
    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Gets or sets CreatedOnUtc alias</summary>
    public DateTime CreatedOnUtc { get => IssuedAtUtc; set => IssuedAtUtc = value; }

    /// <summary>Gets or sets the pass status identifier</summary>
    public int PassStatusId { get; set; }

    /// <summary>Gets or sets the pass status</summary>
    public PassStatus PassStatus
    {
        get => (PassStatus)PassStatusId;
        set => PassStatusId = (int)value;
    }
}
