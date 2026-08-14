using Nop.Core;
using Nop.Core.Domain.Messages;
using Nop.Data;
using Nop.Services.Customers;
using Nop.Services.Messages;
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
    private readonly ICustomerService _customerService;
    private readonly IQueuedEmailService _queuedEmailService;
    private readonly IEmailAccountService _emailAccountService;
    private readonly EmailAccountSettings _emailAccountSettings;
    private readonly IWebHelper _webHelper;

    #endregion

    #region Ctor

    public WaitlistService(
        IRepository<BookingWaitlistEntry> waitlistRepository,
        IRepository<BookingProductConfig> configRepository,
        BookingSystemSettings settings,
        IWhatsAppMessagingService whatsAppMessagingService,
        ICustomerService customerService,
        IQueuedEmailService queuedEmailService,
        IEmailAccountService emailAccountService,
        EmailAccountSettings emailAccountSettings,
        IWebHelper webHelper)
    {
        _waitlistRepository = waitlistRepository;
        _configRepository = configRepository;
        _settings = settings;
        _whatsAppMessagingService = whatsAppMessagingService;
        _customerService = customerService;
        _queuedEmailService = queuedEmailService;
        _emailAccountService = emailAccountService;
        _emailAccountSettings = emailAccountSettings;
        _webHelper = webHelper;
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

    public async Task<BookingWaitlistEntry> JoinWaitlistAsync(int customerId, int configId, DateTime requestedStartUtc, DateTime? requestedEndUtc = null)
    {
        var config = await _configRepository.GetByIdAsync(configId);
        if (config == null || !config.WaitlistEnabled || !_settings.EnableWaitlist)
            throw new InvalidOperationException("Waitlist is not enabled for this item.");

        var alreadyQueued = await _waitlistRepository.Table
            .AnyAsync(w => w.CustomerId == customerId
                        && w.BookingProductConfigId == configId
                        && w.RequestedStartDateTimeUtc == requestedStartUtc
                        && (w.StatusId == (int)WaitlistEntryStatus.Waiting
                            || w.StatusId == (int)WaitlistEntryStatus.Notified));
        if (alreadyQueued)
            throw new InvalidOperationException("You are already on the waitlist for this session.");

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
            RequestedEndDateTimeUtc = requestedEndUtc ?? requestedStartUtc.AddHours(1),
            QueuePosition = currentWaiting + 1,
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

        var topWaitingEntry = await _waitlistRepository.Table
            .Where(w => w.BookingProductConfigId == configId
                     && w.RequestedStartDateTimeUtc == startUtc
                     && w.StatusId == (int)WaitlistEntryStatus.Waiting)
            .OrderBy(w => w.CreatedOnUtc)
            .FirstOrDefaultAsync();

        if (topWaitingEntry == null)
            return;

        topWaitingEntry.Status = WaitlistEntryStatus.Notified;
        topWaitingEntry.NotifiedAtUtc = DateTime.UtcNow;
        topWaitingEntry.OfferExpiresAtUtc = DateTime.UtcNow.AddMinutes(_settings.WaitlistNotificationTimeoutMinutes);
        await _waitlistRepository.UpdateAsync(topWaitingEntry);

        await _whatsAppMessagingService.SendWaitlistInviteAlertAsync(topWaitingEntry);
        await SendWaitlistInviteEmailAsync(topWaitingEntry);
    }

    private async Task SendWaitlistInviteEmailAsync(BookingWaitlistEntry entry)
    {
        var customer = await _customerService.GetCustomerByIdAsync(entry.CustomerId);
        if (customer == null || string.IsNullOrWhiteSpace(customer.Email))
            return;

        var emailAccount = await _emailAccountService.GetEmailAccountByIdAsync(_emailAccountSettings.DefaultEmailAccountId)
            ?? (await _emailAccountService.GetAllEmailAccountsAsync()).FirstOrDefault();
        if (emailAccount == null)
            return;

        var storeUrl = _webHelper.GetStoreLocation();
        var claimLink = $"{storeUrl}booking/claim-slot?token={entry.UniqueReservationToken}";
        var minutes = _settings.WaitlistNotificationTimeoutMinutes > 0 ? _settings.WaitlistNotificationTimeoutMinutes : 15;

        await _queuedEmailService.InsertQueuedEmailAsync(new QueuedEmail
        {
            Priority = QueuedEmailPriority.High,
            From = emailAccount.Email,
            FromName = emailAccount.DisplayName,
            To = customer.Email,
            ToName = customer.Email,
            Subject = "A spot opened for your waitlisted booking",
            Body = $"A seat opened for the session you waitlisted. You have {minutes} minutes to claim it: <a href=\"{claimLink}\">{claimLink}</a>",
            CreatedOnUtc = DateTime.UtcNow,
            EmailAccountId = emailAccount.Id
        });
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
