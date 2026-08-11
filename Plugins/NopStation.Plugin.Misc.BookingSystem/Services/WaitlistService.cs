using Nop.Data;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Services;

/// <summary>
/// Service implementation for waitlist queue management, exclusive 15-minute reservation tokens, and auto-promotion alerts
/// </summary>
public class WaitlistService : IWaitlistService
{
    #region Fields

    private readonly IRepository<BookingWaitlistEntry> _waitlistRepository;
    private readonly IRepository<BookingProductConfig> _configRepository;
    private readonly BookingSystemSettings _settings;
    private readonly IWhatsAppMessagingService _whatsAppMessagingService;

    #endregion

    #region Ctor

    public WaitlistService(
        IRepository<BookingWaitlistEntry> waitlistRepository,
        IRepository<BookingProductConfig> configRepository,
        BookingSystemSettings settings,
        IWhatsAppMessagingService whatsAppMessagingService)
    {
        _waitlistRepository = waitlistRepository;
        _configRepository = configRepository;
        _settings = settings;
        _whatsAppMessagingService = whatsAppMessagingService;
    }

    #endregion

    #region Methods

    public async Task<BookingWaitlistEntry> GetWaitlistEntryByIdAsync(int id)
    {
        return await _waitlistRepository.GetByIdAsync(id);
    }

    public async Task<BookingWaitlistEntry> GetWaitlistEntryByTokenAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        return await _waitlistRepository.Table
            .FirstOrDefaultAsync(w => w.UniqueReservationToken == token);
    }

    public async Task<IList<BookingWaitlistEntry>> GetWaitlistEntriesByConfigIdAsync(int configId, WaitlistEntryStatus? status = null)
    {
        var query = _waitlistRepository.Table.Where(w => w.BookingProductConfigId == configId);

        if (status.HasValue)
            query = query.Where(w => w.StatusId == (int)status.Value);

        return await query.OrderBy(w => w.CreatedOnUtc).ToListAsync();
    }

    public async Task<IList<BookingWaitlistEntry>> GetAllWaitlistEntriesAsync(int? configId = null, WaitlistEntryStatus? status = null)
    {
        var query = _waitlistRepository.Table;

        if (configId.HasValue && configId.Value > 0)
            query = query.Where(w => w.BookingProductConfigId == configId.Value);

        if (status.HasValue)
            query = query.Where(w => w.StatusId == (int)status.Value);

        return await query.OrderByDescending(w => w.CreatedOnUtc).ToListAsync();
    }

    public async Task<IList<BookingWaitlistEntry>> GetWaitlistEntriesByCustomerIdAsync(int customerId)
    {
        return await _waitlistRepository.Table
            .Where(w => w.CustomerId == customerId)
            .OrderByDescending(w => w.CreatedOnUtc)
            .ToListAsync();
    }

    public async Task<BookingWaitlistEntry> JoinWaitlistAsync(int customerId, int configId, DateTime requestedStartUtc)
    {
        var config = await _configRepository.GetByIdAsync(configId);
        if (config == null || !config.WaitlistEnabled || !_settings.EnableWaitlist)
            throw new InvalidOperationException("Waitlist is not enabled for this item.");

        var currentWaiting = await _waitlistRepository.Table
            .Where(w => w.BookingProductConfigId == configId
                     && w.RequestedStartDateTimeUtc == requestedStartUtc
                     && w.StatusId == (int)WaitlistEntryStatus.Waiting)
            .CountAsync();

        if (currentWaiting >= _settings.MaxWaitlistEntriesPerSlot)
            throw new InvalidOperationException("Waitlist queue for this slot is full.");

        var entry = new BookingWaitlistEntry
        {
            BookingProductConfigId = configId,
            CustomerId = customerId,
            RequestedStartDateTimeUtc = requestedStartUtc,
            Status = WaitlistEntryStatus.Waiting,
            UniqueReservationToken = Guid.NewGuid().ToString("N"),
            CreatedOnUtc = DateTime.UtcNow
        };

        await _waitlistRepository.InsertAsync(entry);
        return entry;
    }

    public async Task ProcessAutoPromotionOnCancellationAsync(int configId, DateTime startUtc)
    {
        if (!_settings.AutoPromoteOnCancellation)
            return;

        // Get the first waiting entry in queue for this slot
        var topWaitingEntry = await _waitlistRepository.Table
            .Where(w => w.BookingProductConfigId == configId
                     && w.RequestedStartDateTimeUtc == startUtc
                     && w.StatusId == (int)WaitlistEntryStatus.Waiting)
            .OrderBy(w => w.CreatedOnUtc)
            .FirstOrDefaultAsync();

        if (topWaitingEntry == null)
            return;

        // Promote to Notified status and grant 15-minute exclusive hold window
        topWaitingEntry.Status = WaitlistEntryStatus.Notified;
        topWaitingEntry.OfferExpiresAtUtc = DateTime.UtcNow.AddMinutes(_settings.WaitlistNotificationTimeoutMinutes);
        await _waitlistRepository.UpdateAsync(topWaitingEntry);

        // Send WhatsApp / SMS invitation alert
        await _whatsAppMessagingService.SendWaitlistInviteAlertAsync(topWaitingEntry);
    }

    public async Task ProcessExpiredWaitlistOffersAsync()
    {
        var expiredEntries = await _waitlistRepository.Table
            .Where(w => w.StatusId == (int)WaitlistEntryStatus.Notified
                     && w.OfferExpiresAtUtc.HasValue
                     && w.OfferExpiresAtUtc.Value < DateTime.UtcNow)
            .ToListAsync();

        foreach (var entry in expiredEntries)
        {
            entry.Status = WaitlistEntryStatus.Expired;
            await _waitlistRepository.UpdateAsync(entry);

            // Auto-promote next person in line
            await ProcessAutoPromotionOnCancellationAsync(entry.BookingProductConfigId, entry.RequestedStartDateTimeUtc);
        }
    }

    public async Task<bool> ClaimWaitlistOfferAsync(string token)
    {
        var entry = await GetWaitlistEntryByTokenAsync(token);
        if (entry == null || entry.Status != WaitlistEntryStatus.Notified)
            return false;

        if (entry.OfferExpiresAtUtc.HasValue && entry.OfferExpiresAtUtc.Value < DateTime.UtcNow)
        {
            entry.Status = WaitlistEntryStatus.Expired;
            await _waitlistRepository.UpdateAsync(entry);
            return false;
        }

        entry.Status = WaitlistEntryStatus.Claimed;
        await _waitlistRepository.UpdateAsync(entry);
        return true;
    }

    public async Task UpdateWaitlistEntryAsync(BookingWaitlistEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        await _waitlistRepository.UpdateAsync(entry);
    }

    public async Task DeleteWaitlistEntryAsync(BookingWaitlistEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        await _waitlistRepository.DeleteAsync(entry);
    }

    #endregion
}
