using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Services;

/// <summary>
/// Service interface for HMAC signed QR pass generation, validation, and mobile photo inspection scans
/// </summary>
public interface IQRScanService
{
    Task<QRCodePass> GetPassByGuidAsync(string passGuid);
    Task<QRCodePass> GetPassByOrderItemIdAsync(int orderItemId);
    Task<QRCodePass> GeneratePassForOrderAsync(int orderItemId);
    
    /// <summary>
    /// Validates an encrypted HMAC QR token string scanned by staff
    /// </summary>
    (bool IsValid, string Message, QRCodePass Pass) ValidateScannedToken(string scannedData);

    /// <summary>
    /// Process scan execution (Pickup / Return) with pre/post inspection photo uploads
    /// </summary>
    Task<ScanLog> RecordScanLogAsync(int passId, int scannedByUserId, ScanAction action, List<string> photoUrls);
}
