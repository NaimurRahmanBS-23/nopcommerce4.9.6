using NopStation.Plugin.Misc.BookingSystem.Domains;
using NopStation.Plugin.Misc.BookingSystem.Models;

namespace NopStation.Plugin.Misc.BookingSystem.Services;

/// <summary>
/// Service interface for booking product configurations, resource availability, and dynamic pricing
/// </summary>
public interface IBookingService
{
    #region BookingProductConfig

    Task<BookingProductConfig> GetBookingProductConfigByProductIdAsync(int productId);
    Task<BookingProductConfig> GetBookingProductConfigByIdAsync(int id);
    Task<IList<BookingProductConfig>> GetAllBookingProductConfigsAsync();
    Task InsertBookingProductConfigAsync(BookingProductConfig config);
    Task UpdateBookingProductConfigAsync(BookingProductConfig config);
    Task DeleteBookingProductConfigAsync(BookingProductConfig config);

    #endregion

    #region Resources

    Task<IList<BookingResource>> GetAllResourcesAsync();
    Task<BookingResource> GetResourceByIdAsync(int id);
    Task InsertResourceAsync(BookingResource resource);
    Task UpdateResourceAsync(BookingResource resource);
    Task DeleteResourceAsync(BookingResource resource);

    Task<IList<BookingResourceMapping>> GetResourceMappingsByConfigIdAsync(int configId);
    Task InsertResourceMappingAsync(BookingResourceMapping mapping);
    Task DeleteResourceMappingAsync(BookingResourceMapping mapping);

    Task<IList<ResourceSchedule>> GetResourceSchedulesByResourceIdAsync(int resourceId);
    Task InsertResourceScheduleAsync(ResourceSchedule schedule);
    Task UpdateResourceScheduleAsync(ResourceSchedule schedule);
    Task DeleteResourceScheduleAsync(ResourceSchedule schedule);

    #endregion

    #region Schedule presets & product hours

    Task<IList<BookingSchedulePreset>> GetAllSchedulePresetsAsync();
    Task<BookingSchedulePreset> GetSchedulePresetByIdAsync(int id);
    Task InsertSchedulePresetAsync(BookingSchedulePreset preset);
    Task UpdateSchedulePresetAsync(BookingSchedulePreset preset);
    Task DeleteSchedulePresetAsync(BookingSchedulePreset preset);

    Task<IList<BookingScheduleHour>> GetScheduleHoursAsync(ScheduleHourOwnerType ownerType, int ownerId);
    Task ReplaceScheduleHoursAsync(ScheduleHourOwnerType ownerType, int ownerId, IList<BookingScheduleHour> hours);

    #endregion

    #region Price Rules & Add-on Extras

    Task<IList<BookingPriceRule>> GetPriceRulesByConfigIdAsync(int configId);
    Task<IList<BookingPriceRule>> GetAllPriceRulesAsync(int? configId = null);
    Task<BookingPriceRule> GetPriceRuleByIdAsync(int id);
    Task InsertPriceRuleAsync(BookingPriceRule rule);
    Task UpdatePriceRuleAsync(BookingPriceRule rule);
    Task DeletePriceRuleAsync(BookingPriceRule rule);

    Task<IList<BookingAddonExtra>> GetAddonExtrasByConfigIdAsync(int configId);
    Task<IList<BookingAddonExtra>> GetAllAddonExtrasAsync(int? configId = null);
    Task<BookingAddonExtra> GetAddonExtraByIdAsync(int id);
    Task InsertAddonExtraAsync(BookingAddonExtra addon);
    Task UpdateAddonExtraAsync(BookingAddonExtra addon);
    Task DeleteAddonExtraAsync(BookingAddonExtra addon);

    #endregion

    #region Availability & Pricing Engine

    /// <summary>
    /// Calculates available time slots for a product within a given date range
    /// </summary>
    Task<IList<DateTime>> GetAvailableSlotsAsync(int productId, DateTime startDateUtc, DateTime endDateUtc, int? excludeCustomerId = null, int requestedDurationMinutes = 0);

    Task<IList<BookingSlotInfo>> GetTimedSlotsAsync(int productId, DateTime startDateUtc, DateTime endDateUtc, int? excludeCustomerId = null, int requestedDurationMinutes = 0);

    /// <summary>
    /// Returns per-day open slot counts for a calendar month (key = yyyy-MM-dd)
    /// </summary>
    Task<IDictionary<string, int>> GetMonthAvailabilityAsync(int productId, int year, int month, int? excludeCustomerId = null, int requestedDurationMinutes = 0);

    Task<(IDictionary<string, int> OpenDays, IDictionary<string, int> BookedDays)> GetMonthSlotCountsAsync(int productId, int year, int month, int? excludeCustomerId = null, int requestedDurationMinutes = 0);

    /// <summary>
    /// Checks whether a specific start and end time slot is available
    /// </summary>
    Task<bool> IsSlotAvailableAsync(int productId, DateTime startUtc, DateTime endUtc, int quantity = 1, int? excludeCustomerId = null, int? excludeBookingId = null);

    /// <summary>
    /// Soft-locks the slot in cart so another customer cannot take it until the hold expires.
    /// </summary>
    Task<(bool Success, DateTime? ExpiresAtUtc)> TryPlaceCartHoldAsync(
        int customerId, int storeId, int productId, DateTime startUtc, DateTime endUtc, int quantity, int? shoppingCartItemId = null);

    Task ReleaseCartHoldsForCustomerAsync(int customerId, int storeId, int? productId = null);

    Task ReleaseCartHoldByShoppingCartItemIdAsync(int shoppingCartItemId);

    Task ReleaseExpiredCartHoldsAsync();

    Task<IList<BookingCartHold>> GetActiveCartHoldsForCustomerAsync(int customerId, int storeId);

    Task<BookingCartHold> GetActiveCartHoldAsync(int customerId, int storeId, int productId, int shoppingCartItemId);

    /// <summary>
    /// Calculates total booking price incorporating base product price, surge rates, last-minute flash discounts, duration tiers, and add-on extras
    /// </summary>
    Task<decimal> CalculateBookingPriceAsync(int productId, DateTime startUtc, DateTime endUtc, List<int> selectedAddonIds, int quantity = 1);

    #endregion

    #region Booking Order Items

    Task<BookingOrderItemDetails> GetBookingOrderItemDetailsByIdAsync(int id);
    Task<BookingOrderItemDetails> GetBookingOrderItemDetailsByOrderItemIdAsync(int orderItemId);
    Task<IList<BookingOrderItemDetails>> GetAllBookingOrderItemsAsync(int? configId = null, DateTime? fromUtc = null, DateTime? toUtc = null, BookingStatus? status = null);
    Task InsertBookingOrderItemDetailsAsync(BookingOrderItemDetails details);
    Task UpdateBookingOrderItemDetailsAsync(BookingOrderItemDetails details);

    #endregion
}
