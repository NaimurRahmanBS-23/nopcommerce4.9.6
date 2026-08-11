using Nop.Web.Framework.Models;

namespace NopStation.Plugin.Misc.BookingSystem.Areas.Admin.Models;

/// <summary>
/// Lightweight JSON body for the scanner endpoint (avoid BaseNopModel [FromBody] binding issues).
/// </summary>
public class ScanValidateRequest
{
    public string ScannedPayload { get; set; }
}

public record ScanModel : BaseNopModel
{
    public string ScannedPayload { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; }
    public int PassId { get; set; }
    public string PassGuid { get; set; }
    public string PassStatus { get; set; }
    public int OrderItemId { get; set; }
    public int OrderId { get; set; }
    public string CustomerName { get; set; }
    public string ProductName { get; set; }
    public DateTime StartDateTimeUtc { get; set; }
    public DateTime EndDateTimeUtc { get; set; }
    public List<ScanLogModel> HistoricalLogs { get; set; } = new();
}

public record ScanLogModel : BaseNopEntityModel
{
    public string ScannedByUserName { get; set; }
    public DateTime ScannedAtUtc { get; set; }
    public string ActionPerformed { get; set; }
    public List<string> CapturedPhotoUrls { get; set; } = new();
}
