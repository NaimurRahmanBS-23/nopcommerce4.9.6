using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Nop.Data;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Services;

/// <summary>
/// Service implementation for HMAC-SHA256 digital pass signing, QR scanner validation, and pickup/return photo inspection logs
/// </summary>
public class QRScanService : IQRScanService
{
    #region Fields

    private readonly IRepository<QRCodePass> _passRepository;
    private readonly IRepository<ScanLog> _scanLogRepository;
    private readonly IRepository<BookingOrderItemDetails> _orderItemDetailsRepository;
    private readonly BookingSystemSettings _settings;

    #endregion

    #region Ctor

    public QRScanService(
        IRepository<QRCodePass> passRepository,
        IRepository<ScanLog> scanLogRepository,
        IRepository<BookingOrderItemDetails> orderItemDetailsRepository,
        BookingSystemSettings settings)
    {
        _passRepository = passRepository;
        _scanLogRepository = scanLogRepository;
        _orderItemDetailsRepository = orderItemDetailsRepository;
        _settings = settings;
    }

    #endregion

    #region Methods

    public async Task<QRCodePass> GetPassByGuidAsync(string passGuid)
    {
        if (string.IsNullOrWhiteSpace(passGuid))
            return null;

        return await _passRepository.Table.FirstOrDefaultAsync(p => p.PassGuid == passGuid);
    }

    public async Task<QRCodePass> GetPassByOrderItemIdAsync(int orderItemId)
    {
        var details = await _orderItemDetailsRepository.Table.FirstOrDefaultAsync(d => d.OrderItemId == orderItemId);
        if (details == null)
            return null;

        return await _passRepository.Table.FirstOrDefaultAsync(p => p.BookingOrderItemDetailsId == details.Id);
    }

    public async Task<QRCodePass> GeneratePassForOrderAsync(int orderItemId)
    {
        var details = await _orderItemDetailsRepository.Table.FirstOrDefaultAsync(d => d.OrderItemId == orderItemId);
        if (details == null)
            return null;

        var existingPass = await _passRepository.Table.FirstOrDefaultAsync(p => p.BookingOrderItemDetailsId == details.Id);
        if (existingPass != null)
            return existingPass;

        var passGuid = Guid.NewGuid().ToString("N");
        var signature = GenerateHmacSignature(passGuid, details.Id.ToString());

        var pass = new QRCodePass
        {
            BookingOrderItemDetailsId = details.Id,
            PassGuid = passGuid,
            EncryptedSignature = signature,
            PassStatus = PassStatus.Active,
            CreatedOnUtc = DateTime.UtcNow
        };

        await _passRepository.InsertAsync(pass);
        return pass;
    }

    public (bool IsValid, string Message, QRCodePass Pass) ValidateScannedToken(string scannedData)
    {
        if (string.IsNullOrWhiteSpace(scannedData))
            return (false, "Invalid QR code payload", null);

        // Expected payload format: "GUID:SIGNATURE"
        var parts = scannedData.Split(':');
        if (parts.Length != 2)
            return (false, "Malformed QR code signature", null);

        var passGuid = parts[0];
        var scannedSignature = parts[1];

        var pass = _passRepository.Table.FirstOrDefault(p => p.PassGuid == passGuid);
        if (pass == null)
            return (false, "Pass not found in system", null);

        if (pass.PassStatus == PassStatus.Revoked)
            return (false, "Pass has been revoked by store admin", pass);

        if (pass.PassStatus == PassStatus.Expired)
            return (false, "Pass has expired", pass);

        var expectedSignature = GenerateHmacSignature(passGuid, pass.BookingOrderItemDetailsId.ToString());
        if (!string.Equals(scannedSignature, expectedSignature, StringComparison.OrdinalIgnoreCase))
            return (false, "Tamper attempt detected - invalid HMAC signature!", pass);

        return (true, "Valid Pass", pass);
    }

    public async Task<ScanLog> RecordScanLogAsync(int passId, int scannedByUserId, ScanAction action, List<string> photoUrls)
    {
        var pass = await _passRepository.GetByIdAsync(passId);
        if (pass == null)
            throw new ArgumentException("Invalid pass identifier", nameof(passId));

        var log = new ScanLog
        {
            QRCodePassId = passId,
            ScannedByUserId = scannedByUserId,
            ScannedAtUtc = DateTime.UtcNow,
            ActionPerformed = action,
            CapturedPhotoUrlsJson = photoUrls != null && photoUrls.Count > 0 ? JsonSerializer.Serialize(photoUrls) : "[]"
        };

        await _scanLogRepository.InsertAsync(log);

        // Auto transition status if enabled
        if (_settings.AutoUpdateStatusOnScan)
        {
            var details = await _orderItemDetailsRepository.GetByIdAsync(pass.BookingOrderItemDetailsId);
            if (details != null)
            {
                if (action == ScanAction.CheckIn)
                {
                    details.BookingStatus = BookingStatus.PickedUp;
                    await _orderItemDetailsRepository.UpdateAsync(details);
                }
                else if (action == ScanAction.Return)
                {
                    details.BookingStatus = BookingStatus.Returned;
                    pass.PassStatus = PassStatus.Used;
                    await _orderItemDetailsRepository.UpdateAsync(details);
                    await _passRepository.UpdateAsync(pass);
                }
            }
        }

        return log;
    }

    #endregion

    #region Utilities

    private string GenerateHmacSignature(string passGuid, string detailsId)
    {
        var raw = $"{passGuid}|{detailsId}";
        var keyBytes = Encoding.UTF8.GetBytes(_settings.QRCodeSecretKey ?? "DefaultSecretKey");
        using var hmac = new HMACSHA256(keyBytes);
        var hashBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    #endregion
}
