using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Services;

/// <summary>
/// Service interface for managing the smart waitlist queue, auto-invites on cancellation, and timed reservation holds
/// </summary>
public interface IWaitlistService
{
    Task<BookingWaitlistEntry> GetWaitlistEntryByIdAsync(int id);
    Task<BookingWaitlistEntry> GetWaitlistEntryByTokenAsync(string token);
    Task<IList<BookingWaitlistEntry>> GetWaitlistEntriesByConfigIdAsync(int configId, WaitlistEntryStatus? status = null);
    Task<IList<BookingWaitlistEntry>> GetAllWaitlistEntriesAsync(int? configId = null, WaitlistEntryStatus? status = null);
    Task<IList<BookingWaitlistEntry>> GetWaitlistEntriesByCustomerIdAsync(int customerId);
    
    /// <summary>
    /// Adds a customer to the waitlist queue for a product slot
    /// </summary>
    Task<BookingWaitlistEntry> JoinWaitlistAsync(int customerId, int configId, DateTime requestedStartUtc, DateTime? requestedEndUtc = null);

    /// <summary>
    /// Processes cancellations and automatically promotes the #1 waitlisted customer, sending them a locked 15-minute reservation link
    /// </summary>
    Task ProcessAutoPromotionOnCancellationAsync(int configId, DateTime startUtc);

    /// <summary>
    /// Process expired waitlist offers and promote the next person in queue
    /// </summary>
    Task ProcessExpiredWaitlistOffersAsync();

    /// <summary>
    /// Validates and claims a waitlist reservation token when checking out
    /// </summary>
    Task<bool> ClaimWaitlistOfferAsync(string token);

    Task UpdateWaitlistEntryAsync(BookingWaitlistEntry entry);
    Task DeleteWaitlistEntryAsync(BookingWaitlistEntry entry);
}
