using Nop.Core;

namespace NopStation.Plugin.Misc.BookingSystem.Domains;

/// <summary>
/// Represents a single QR scan event recorded by a clerk at the point of pickup/return
/// </summary>
public class ScanLog : BaseEntity
{
    /// <summary>Gets or sets the QR code pass identifier that was scanned</summary>
    public int QRCodePassId { get; set; }

    /// <summary>Gets or sets the identifier of the user (admin/vendor) who performed the scan</summary>
    public int ScannedByUserId { get; set; }

    /// <summary>Gets or sets the date/time (UTC) the scan occurred</summary>
    public DateTime ScannedAtUtc { get; set; }

    /// <summary>Gets or sets the action identifier recorded by the scan</summary>
    public int ActionId { get; set; }

    /// <summary>Gets or sets ActionPerformed</summary>
    public ScanAction ActionPerformed
    {
        get => (ScanAction)ActionId;
        set => ActionId = (int)value;
    }

    /// <summary>Gets or sets captured inspection photo URLs JSON</summary>
    public string CapturedPhotoUrlsJson { get; set; } = "[]";

    /// <summary>Gets or sets the location where the scan took place</summary>
    public string Location { get; set; }
}
