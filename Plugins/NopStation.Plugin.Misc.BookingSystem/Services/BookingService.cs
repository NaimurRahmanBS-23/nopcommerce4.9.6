using Nop.Core.Domain.Catalog;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Helpers;
using NopStation.Plugin.Misc.BookingSystem.Domains;
using NopStation.Plugin.Misc.BookingSystem.Models;

namespace NopStation.Plugin.Misc.BookingSystem.Services;

/// <summary>
/// Core service implementation for booking configurations, slot availability, dynamic pricing, and resource management
/// </summary>
public class BookingService : IBookingService
{
    #region Fields

    private readonly IRepository<BookingProductConfig> _configRepository;
    private readonly IRepository<BookingResource> _resourceRepository;
    private readonly IRepository<BookingResourceMapping> _resourceMappingRepository;
    private readonly IRepository<ResourceSchedule> _resourceScheduleRepository;
    private readonly IRepository<BookingPriceRule> _priceRuleRepository;
    private readonly IRepository<BookingAddonExtra> _addonExtraRepository;
    private readonly IRepository<BookingOrderItemDetails> _orderItemDetailsRepository;
    private readonly IRepository<BookingWaitlistEntry> _waitlistRepository;
    private readonly IRepository<BookingCartHold> _cartHoldRepository;
    private readonly IRepository<BookingSchedulePreset> _schedulePresetRepository;
    private readonly IRepository<BookingScheduleHour> _scheduleHourRepository;
    private readonly IRepository<Product> _productRepository;
    private readonly IDateTimeHelper _dateTimeHelper;
    private readonly BookingSystemSettings _settings;

    #endregion

    #region Ctor

    public BookingService(
        IRepository<BookingProductConfig> configRepository,
        IRepository<BookingResource> resourceRepository,
        IRepository<BookingResourceMapping> resourceMappingRepository,
        IRepository<ResourceSchedule> resourceScheduleRepository,
        IRepository<BookingPriceRule> priceRuleRepository,
        IRepository<BookingAddonExtra> addonExtraRepository,
        IRepository<BookingOrderItemDetails> orderItemDetailsRepository,
        IRepository<BookingWaitlistEntry> waitlistRepository,
        IRepository<BookingCartHold> cartHoldRepository,
        IRepository<BookingSchedulePreset> schedulePresetRepository,
        IRepository<BookingScheduleHour> scheduleHourRepository,
        IRepository<Product> productRepository,
        IDateTimeHelper dateTimeHelper,
        BookingSystemSettings settings)
    {
        _configRepository = configRepository;
        _resourceRepository = resourceRepository;
        _resourceMappingRepository = resourceMappingRepository;
        _resourceScheduleRepository = resourceScheduleRepository;
        _priceRuleRepository = priceRuleRepository;
        _addonExtraRepository = addonExtraRepository;
        _orderItemDetailsRepository = orderItemDetailsRepository;
        _waitlistRepository = waitlistRepository;
        _cartHoldRepository = cartHoldRepository;
        _schedulePresetRepository = schedulePresetRepository;
        _scheduleHourRepository = scheduleHourRepository;
        _productRepository = productRepository;
        _dateTimeHelper = dateTimeHelper;
        _settings = settings;
    }

    #endregion

    #region BookingProductConfig

    public async Task<BookingProductConfig> GetBookingProductConfigByProductIdAsync(int productId)
    {
        return await _configRepository.Table.FirstOrDefaultAsync(c => c.ProductId == productId);
    }

    public async Task<BookingProductConfig> GetBookingProductConfigByIdAsync(int id)
    {
        return await _configRepository.GetByIdAsync(id);
    }

    public async Task<IList<BookingProductConfig>> GetAllBookingProductConfigsAsync()
    {
        return await _configRepository.GetAllAsync(query => query.OrderBy(c => c.Id));
    }

    public async Task InsertBookingProductConfigAsync(BookingProductConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        await _configRepository.InsertAsync(config);
    }

    public async Task UpdateBookingProductConfigAsync(BookingProductConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        await _configRepository.UpdateAsync(config);
    }

    public async Task DeleteBookingProductConfigAsync(BookingProductConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        await ReplaceScheduleHoursAsync(ScheduleHourOwnerType.ProductConfig, config.Id, new List<BookingScheduleHour>());
        await _configRepository.DeleteAsync(config);
    }

    #endregion

    #region Resources

    public async Task<IList<BookingResource>> GetAllResourcesAsync()
    {
        return await _resourceRepository.GetAllAsync(query => query.OrderBy(r => r.Name));
    }

    public async Task<BookingResource> GetResourceByIdAsync(int id)
    {
        return await _resourceRepository.GetByIdAsync(id);
    }

    public async Task InsertResourceAsync(BookingResource resource)
    {
        ArgumentNullException.ThrowIfNull(resource);
        await _resourceRepository.InsertAsync(resource);
    }

    public async Task UpdateResourceAsync(BookingResource resource)
    {
        ArgumentNullException.ThrowIfNull(resource);
        await _resourceRepository.UpdateAsync(resource);
    }

    public async Task DeleteResourceAsync(BookingResource resource)
    {
        ArgumentNullException.ThrowIfNull(resource);
        await _resourceRepository.DeleteAsync(resource);
    }

    public async Task<IList<BookingResourceMapping>> GetResourceMappingsByConfigIdAsync(int configId)
    {
        return await _resourceMappingRepository.Table
            .Where(m => m.BookingProductConfigId == configId)
            .ToListAsync();
    }

    public async Task InsertResourceMappingAsync(BookingResourceMapping mapping)
    {
        ArgumentNullException.ThrowIfNull(mapping);
        await _resourceMappingRepository.InsertAsync(mapping);
    }

    public async Task DeleteResourceMappingAsync(BookingResourceMapping mapping)
    {
        ArgumentNullException.ThrowIfNull(mapping);
        await _resourceMappingRepository.DeleteAsync(mapping);
    }

    public async Task<IList<ResourceSchedule>> GetResourceSchedulesByResourceIdAsync(int resourceId)
    {
        // Materialize first: LinqToDB cannot translate TimeSpan OrderBy to SQL in this stack
        var list = await _resourceScheduleRepository.Table
            .Where(s => s.ResourceId == resourceId)
            .ToListAsync();

        return list
            .OrderBy(s => s.DayOfWeek)
            .ThenBy(s => s.StartTime)
            .ToList();
    }

    public async Task InsertResourceScheduleAsync(ResourceSchedule schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        await _resourceScheduleRepository.InsertAsync(schedule);
    }

    public async Task UpdateResourceScheduleAsync(ResourceSchedule schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        await _resourceScheduleRepository.UpdateAsync(schedule);
    }

    public async Task DeleteResourceScheduleAsync(ResourceSchedule schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        await _resourceScheduleRepository.DeleteAsync(schedule);
    }

    #endregion

    #region Schedule presets & product hours

    public async Task<IList<BookingSchedulePreset>> GetAllSchedulePresetsAsync()
    {
        return await _schedulePresetRepository.GetAllAsync(query => query.OrderBy(p => p.DisplayOrder).ThenBy(p => p.Name));
    }

    public async Task<BookingSchedulePreset> GetSchedulePresetByIdAsync(int id)
    {
        return await _schedulePresetRepository.GetByIdAsync(id);
    }

    public async Task InsertSchedulePresetAsync(BookingSchedulePreset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);
        await _schedulePresetRepository.InsertAsync(preset);
    }

    public async Task UpdateSchedulePresetAsync(BookingSchedulePreset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);
        await _schedulePresetRepository.UpdateAsync(preset);
    }

    public async Task DeleteSchedulePresetAsync(BookingSchedulePreset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);
        var hours = await GetScheduleHoursAsync(ScheduleHourOwnerType.Preset, preset.Id);
        foreach (var hour in hours)
            await _scheduleHourRepository.DeleteAsync(hour);
        await _schedulePresetRepository.DeleteAsync(preset);
    }

    public async Task<IList<BookingScheduleHour>> GetScheduleHoursAsync(ScheduleHourOwnerType ownerType, int ownerId)
    {
        var ownerTypeId = (int)ownerType;
        var list = await _scheduleHourRepository.Table
            .Where(h => h.OwnerTypeId == ownerTypeId && h.OwnerId == ownerId)
            .ToListAsync();

        return list.OrderBy(h => h.DayOfWeek).ThenBy(h => h.StartMinutes).ToList();
    }

    public async Task ReplaceScheduleHoursAsync(ScheduleHourOwnerType ownerType, int ownerId, IList<BookingScheduleHour> hours)
    {
        var existing = await GetScheduleHoursAsync(ownerType, ownerId);
        foreach (var hour in existing)
            await _scheduleHourRepository.DeleteAsync(hour);

        if (hours == null)
            return;

        foreach (var hour in hours)
        {
            hour.OwnerType = ownerType;
            hour.OwnerId = ownerId;
            await _scheduleHourRepository.InsertAsync(hour);
        }
    }

    #endregion

    #region Price Rules & Add-on Extras

    public async Task<IList<BookingPriceRule>> GetPriceRulesByConfigIdAsync(int configId)
    {
        return await _priceRuleRepository.Table
            .Where(r => r.BookingProductConfigId == configId && r.Active)
            .OrderBy(r => r.DisplayOrder)
            .ToListAsync();
    }

    public async Task<IList<BookingPriceRule>> GetAllPriceRulesAsync(int? configId = null)
    {
        var query = _priceRuleRepository.Table;
        if (configId.HasValue && configId.Value > 0)
            query = query.Where(r => r.BookingProductConfigId == configId.Value);

        return await query.OrderBy(r => r.DisplayOrder).ThenBy(r => r.Name).ToListAsync();
    }

    public async Task<BookingPriceRule> GetPriceRuleByIdAsync(int id)
    {
        return await _priceRuleRepository.GetByIdAsync(id);
    }

    public async Task InsertPriceRuleAsync(BookingPriceRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        await _priceRuleRepository.InsertAsync(rule);
    }

    public async Task UpdatePriceRuleAsync(BookingPriceRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        await _priceRuleRepository.UpdateAsync(rule);
    }

    public async Task DeletePriceRuleAsync(BookingPriceRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        await _priceRuleRepository.DeleteAsync(rule);
    }

    public async Task<IList<BookingAddonExtra>> GetAddonExtrasByConfigIdAsync(int configId)
    {
        return await _addonExtraRepository.Table
            .Where(a => a.BookingProductConfigId == configId)
            .OrderBy(a => a.DisplayOrder)
            .ToListAsync();
    }

    public async Task<IList<BookingAddonExtra>> GetAllAddonExtrasAsync(int? configId = null)
    {
        var query = _addonExtraRepository.Table;
        if (configId.HasValue && configId.Value > 0)
            query = query.Where(a => a.BookingProductConfigId == configId.Value);

        return await query.OrderBy(a => a.DisplayOrder).ThenBy(a => a.Name).ToListAsync();
    }

    public async Task<BookingAddonExtra> GetAddonExtraByIdAsync(int id)
    {
        return await _addonExtraRepository.GetByIdAsync(id);
    }

    public async Task InsertAddonExtraAsync(BookingAddonExtra addon)
    {
        ArgumentNullException.ThrowIfNull(addon);
        await _addonExtraRepository.InsertAsync(addon);
    }

    public async Task UpdateAddonExtraAsync(BookingAddonExtra addon)
    {
        ArgumentNullException.ThrowIfNull(addon);
        await _addonExtraRepository.UpdateAsync(addon);
    }

    public async Task DeleteAddonExtraAsync(BookingAddonExtra addon)
    {
        ArgumentNullException.ThrowIfNull(addon);
        await _addonExtraRepository.DeleteAsync(addon);
    }

    #endregion

    #region Availability & Pricing Engine

    public async Task<IList<DateTime>> GetAvailableSlotsAsync(int productId, DateTime startDateUtc, DateTime endDateUtc, int? excludeCustomerId = null, int requestedDurationMinutes = 0)
    {
        var config = await GetBookingProductConfigByProductIdAsync(productId);
        if (config == null || !config.Enabled)
            return new List<DateTime>();

        if (endDateUtc <= startDateUtc)
            return new List<DateTime>();

        var slots = new List<DateTime>();
        var slotMinutes = config.SlotLengthMinutes > 0 ? config.SlotLengthMinutes : 1440;
        var leadTimeThreshold = DateTime.UtcNow.AddHours(config.LeadTimeHours);

        // Day-based products (rental / accommodation): one start-date candidate per store-local operating day
        if (config.SlotLengthMinutes <= 0)
        {
            var day = ToStoreLocal(startDateUtc).Date;
            var lastLocal = ToStoreLocal(endDateUtc);
            var lastDay = lastLocal.TimeOfDay == TimeSpan.Zero ? lastLocal.Date : lastLocal.Date.AddDays(1);
            while (day < lastDay)
            {
                var dayStartUtc = ToUtcFromStoreLocal(day);
                var dayEndUtc = ToUtcFromStoreLocal(day.AddDays(1));
                if (dayStartUtc >= leadTimeThreshold && await IsSlotAvailableAsync(productId, dayStartUtc, dayEndUtc, excludeCustomerId: excludeCustomerId))
                    slots.Add(dayStartUtc);
                day = day.AddDays(1);
            }

            return slots;
        }

        var timed = await GetTimedSlotsAsync(productId, startDateUtc, endDateUtc, excludeCustomerId, requestedDurationMinutes);
        return timed.Where(s => s.IsAvailable).Select(s => s.StartUtc).ToList();
    }

    public async Task<IList<BookingSlotInfo>> GetTimedSlotsAsync(int productId, DateTime startDateUtc, DateTime endDateUtc, int? excludeCustomerId = null, int requestedDurationMinutes = 0)
    {
        var config = await GetBookingProductConfigByProductIdAsync(productId);
        if (config == null || !config.Enabled || config.SlotLengthMinutes <= 0)
            return new List<BookingSlotInfo>();

        if (endDateUtc <= startDateUtc)
            return new List<BookingSlotInfo>();

        var slotMinutes = config.SlotLengthMinutes;
        var durationMinutes = ResolveTimedDurationMinutes(config, requestedDurationMinutes);
        var leadTimeThreshold = DateTime.UtcNow.AddHours(config.LeadTimeHours);
        var capacity = config.AvailableQuantity > 0 ? config.AvailableQuantity : 1;
        var windows = await GetWorkingWindowsAsync(config, startDateUtc, endDateUtc);
        var result = new List<BookingSlotInfo>();

        foreach (var window in windows)
        {
            var current = window.StartUtc;
            while (current.AddMinutes(durationMinutes) <= window.EndUtc)
            {
                var slotEnd = current.AddMinutes(durationMinutes);
                if (current >= leadTimeThreshold && current >= startDateUtc && current < endDateUtc)
                {
                    var used = await GetUsedCapacityAsync(config, current, slotEnd, excludeCustomerId);
                    result.Add(new BookingSlotInfo
                    {
                        StartUtc = current,
                        EndUtc = slotEnd,
                        Capacity = capacity,
                        BookedQuantity = used
                    });
                }

                current = current.AddMinutes(slotMinutes);
            }
        }

        return result;
    }

    public async Task<IDictionary<string, int>> GetMonthAvailabilityAsync(int productId, int year, int month, int? excludeCustomerId = null, int requestedDurationMinutes = 0)
    {
        if (year < 2000 || month is < 1 or > 12)
            return new Dictionary<string, int>();

        var start = ToUtcFromStoreLocal(new DateTime(year, month, 1));
        var end = ToUtcFromStoreLocal(new DateTime(year, month, 1).AddMonths(1));
        var slots = await GetAvailableSlotsAsync(productId, start, end, excludeCustomerId, requestedDurationMinutes);

        return slots
            .GroupBy(ToStoreLocalDateKey)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    public async Task<(IDictionary<string, int> OpenDays, IDictionary<string, int> BookedDays)> GetMonthSlotCountsAsync(int productId, int year, int month, int? excludeCustomerId = null, int requestedDurationMinutes = 0)
    {
        if (year < 2000 || month is < 1 or > 12)
            return (new Dictionary<string, int>(), new Dictionary<string, int>());

        var start = ToUtcFromStoreLocal(new DateTime(year, month, 1));
        var end = ToUtcFromStoreLocal(new DateTime(year, month, 1).AddMonths(1));
        var timed = await GetTimedSlotsAsync(productId, start, end, excludeCustomerId, requestedDurationMinutes);
        if (timed.Count == 0)
        {
            var openOnly = await GetMonthAvailabilityAsync(productId, year, month, excludeCustomerId, requestedDurationMinutes);
            return (openOnly, new Dictionary<string, int>());
        }

        var open = timed.Where(s => s.IsAvailable)
            .GroupBy(s => ToStoreLocalDateKey(s.StartUtc))
            .ToDictionary(g => g.Key, g => g.Count());
        var booked = timed.Where(s => !s.IsAvailable)
            .GroupBy(s => ToStoreLocalDateKey(s.StartUtc))
            .ToDictionary(g => g.Key, g => g.Count());
        return (open, booked);
    }

    public async Task<bool> IsSlotAvailableAsync(int productId, DateTime startUtc, DateTime endUtc, int quantity = 1, int? excludeCustomerId = null, int? excludeBookingId = null)
    {
        var config = await GetBookingProductConfigByProductIdAsync(productId);
        if (config == null || !config.Enabled)
            return false;

        if (endUtc <= startUtc)
            return false;

        // Lead time check
        if (startUtc < DateTime.UtcNow.AddHours(config.LeadTimeHours))
            return false;

        // Working hours / schedule check
        if (!await IsWithinWorkingHoursAsync(config, startUtc, endUtc))
            return false;

        // Minimum & Maximum Duration check (days for rental/stay, hours for appointment/event)
        if (config.BookingType is BookingType.Rental or BookingType.Accommodation)
        {
            var durationDays = Math.Max(1, Math.Ceiling((endUtc - startUtc).TotalDays));
            if (config.MinDuration > 0 && durationDays < config.MinDuration)
                return false;
            if (config.MaxDuration > 0 && durationDays > config.MaxDuration)
                return false;
        }
        else
        {
            var durationMinutes = (endUtc - startUtc).TotalMinutes;
            if (config.MinDuration > 0 && durationMinutes < config.MinDuration * 60)
                return false;
            if (config.MaxDuration > 0 && durationMinutes > config.MaxDuration * 60)
                return false;
        }

        var usedCapacity = await GetUsedCapacityAsync(config, startUtc, endUtc, excludeCustomerId, excludeBookingId);
        var maxCapacity = config.AvailableQuantity > 0 ? config.AvailableQuantity : 1;
        if (usedCapacity + quantity > maxCapacity)
            return false;

        return true;
    }

    public async Task<(bool Success, DateTime? ExpiresAtUtc)> TryPlaceCartHoldAsync(
        int customerId, int storeId, int productId, DateTime startUtc, DateTime endUtc, int quantity, int? shoppingCartItemId = null)
    {
        var config = await GetBookingProductConfigByProductIdAsync(productId);
        if (config == null || !config.Enabled)
            return (false, null);

        await ReleaseExpiredCartHoldsAsync();
        await ReleaseCartHoldsForCustomerAsync(customerId, storeId, productId);

        if (!await IsSlotAvailableAsync(productId, startUtc, endUtc, quantity, customerId))
            return (false, null);

        var holdMinutes = GetCartHoldMinutes(config.BookingType);
        var now = DateTime.UtcNow;
        var hold = new BookingCartHold
        {
            CustomerId = customerId,
            StoreId = storeId,
            ProductId = productId,
            BookingProductConfigId = config.Id,
            ShoppingCartItemId = shoppingCartItemId,
            StartDateTimeUtc = startUtc,
            EndDateTimeUtc = endUtc,
            Quantity = Math.Max(1, quantity),
            CreatedOnUtc = now,
            ExpiresAtUtc = now.AddMinutes(holdMinutes)
        };
        await _cartHoldRepository.InsertAsync(hold);

        var maxCapacity = config.AvailableQuantity > 0 ? config.AvailableQuantity : 1;
        var buffer = CapacityBuffer(config);
        var used = (await _orderItemDetailsRepository.Table
                .Where(b => b.BookingProductConfigId == config.Id
                         && b.BookingStatusId != (int)BookingStatus.Cancelled
                         && b.StartDateTimeUtc < endUtc.Add(buffer)
                         && b.EndDateTimeUtc > startUtc.Subtract(buffer))
                .ToListAsync())
            .Sum(ParseBookedQuantity);
        used += await GetActiveHoldQuantityAsync(config.Id, startUtc.Subtract(buffer), endUtc.Add(buffer), excludeCustomerId: null);
        if (used > maxCapacity)
        {
            await _cartHoldRepository.DeleteAsync(hold);
            return (false, null);
        }

        return (true, hold.ExpiresAtUtc);
    }

    public async Task ReleaseCartHoldsForCustomerAsync(int customerId, int storeId, int? productId = null)
    {
        var query = _cartHoldRepository.Table.Where(h => h.CustomerId == customerId && h.StoreId == storeId);
        if (productId.HasValue)
            query = query.Where(h => h.ProductId == productId.Value);

        var holds = await query.ToListAsync();
        foreach (var hold in holds)
            await _cartHoldRepository.DeleteAsync(hold);
    }

    public async Task ReleaseCartHoldByShoppingCartItemIdAsync(int shoppingCartItemId)
    {
        var holds = await _cartHoldRepository.Table
            .Where(h => h.ShoppingCartItemId == shoppingCartItemId)
            .ToListAsync();
        foreach (var hold in holds)
            await _cartHoldRepository.DeleteAsync(hold);
    }

    public async Task ReleaseExpiredCartHoldsAsync()
    {
        var now = DateTime.UtcNow;
        var expired = await _cartHoldRepository.Table
            .Where(h => h.ExpiresAtUtc <= now)
            .ToListAsync();
        foreach (var hold in expired)
            await _cartHoldRepository.DeleteAsync(hold);
    }

    public async Task<IList<BookingCartHold>> GetActiveCartHoldsForCustomerAsync(int customerId, int storeId)
    {
        var now = DateTime.UtcNow;
        return await _cartHoldRepository.Table
            .Where(h => h.CustomerId == customerId && h.StoreId == storeId && h.ExpiresAtUtc > now)
            .OrderBy(h => h.ExpiresAtUtc)
            .ToListAsync();
    }

    public async Task<BookingCartHold> GetActiveCartHoldAsync(int customerId, int storeId, int productId, int shoppingCartItemId)
    {
        var now = DateTime.UtcNow;
        var query = _cartHoldRepository.Table.Where(h =>
            h.CustomerId == customerId
            && h.StoreId == storeId
            && h.ExpiresAtUtc > now);

        if (shoppingCartItemId > 0)
        {
            var byItem = await query.FirstOrDefaultAsync(h => h.ShoppingCartItemId == shoppingCartItemId);
            if (byItem != null)
                return byItem;
        }

        return await query.FirstOrDefaultAsync(h => h.ProductId == productId);
    }

    private async Task<int> GetActiveHoldQuantityAsync(int configId, DateTime searchStart, DateTime searchEnd, int? excludeCustomerId)
    {
        var now = DateTime.UtcNow;
        var query = _cartHoldRepository.Table.Where(h =>
            h.BookingProductConfigId == configId
            && h.ExpiresAtUtc > now
            && h.StartDateTimeUtc < searchEnd
            && h.EndDateTimeUtc > searchStart);

        if (excludeCustomerId.HasValue)
            query = query.Where(h => h.CustomerId != excludeCustomerId.Value);

        var holds = await query.ToListAsync();
        return holds.Sum(h => Math.Max(1, h.Quantity));
    }

    /// <summary>
    /// Ticketed events are independent sessions; a 2:00 class must not consume 3:00 seats.
    /// Buffer still applies to exclusive resources (appointments, rooms, rentals).
    /// </summary>
    private static TimeSpan CapacityBuffer(BookingProductConfig config)
    {
        if (config.BookingType == BookingType.Event)
            return TimeSpan.Zero;

        return TimeSpan.FromMinutes(Math.Max(0, config.BufferTimeMinutes));
    }

    private async Task<int> GetUsedCapacityAsync(BookingProductConfig config, DateTime startUtc, DateTime endUtc, int? excludeCustomerId, int? excludeBookingId = null)
    {
        var buffer = CapacityBuffer(config);
        var searchStart = startUtc.Subtract(buffer);
        var searchEnd = endUtc.Add(buffer);

        var overlapping = await _orderItemDetailsRepository.Table
            .Where(b => b.BookingProductConfigId == config.Id
                     && b.BookingStatusId != (int)BookingStatus.Cancelled
                     && b.StartDateTimeUtc < searchEnd
                     && b.EndDateTimeUtc > searchStart)
            .ToListAsync();

        if (excludeBookingId.HasValue)
            overlapping = overlapping.Where(b => b.Id != excludeBookingId.Value).ToList();

        return overlapping.Sum(ParseBookedQuantity)
               + await GetActiveHoldQuantityAsync(config.Id, searchStart, searchEnd, excludeCustomerId);
    }

    private static int ResolveTimedDurationMinutes(BookingProductConfig config, int requestedDurationMinutes)
    {
        var slotMinutes = config.SlotLengthMinutes > 0 ? config.SlotLengthMinutes : 60;
        var duration = requestedDurationMinutes > 0
            ? requestedDurationMinutes
            : Math.Max(slotMinutes, config.MinDuration > 0 ? config.MinDuration * 60 : slotMinutes);

        duration = Math.Max(duration, slotMinutes);
        if (config.MinDuration > 0)
            duration = Math.Max(duration, config.MinDuration * 60);
        if (config.MaxDuration > 0)
            duration = Math.Min(duration, config.MaxDuration * 60);

        return duration;
    }

    private int GetCartHoldMinutes(BookingType type)
    {
        var configured = _settings.CartHoldMinutes > 0 ? _settings.CartHoldMinutes : 15;
        // Rooms and rentals need a longer exclusive window; appointments/events can be shorter.
        return type is BookingType.Accommodation or BookingType.Rental
            ? Math.Max(configured, 15)
            : configured;
    }

    private async Task<bool> IsWithinWorkingHoursAsync(BookingProductConfig config, DateTime startUtc, DateTime endUtc)
    {
        // Day-based bookings only need an operating day on the start date
        if (config.SlotLengthMinutes <= 0)
        {
            var dayWindows = await GetWorkingWindowsAsync(config, startUtc, startUtc.AddSeconds(1));
            return dayWindows.Any();
        }

        var windows = await GetWorkingWindowsAsync(config, startUtc, endUtc);
        return windows.Any(w => startUtc >= w.StartUtc && endUtc <= w.EndUtc);
    }

    private async Task<IList<(DateTime StartUtc, DateTime EndUtc)>> GetWorkingWindowsAsync(
        BookingProductConfig config, DateTime rangeStartUtc, DateTime rangeEndUtc)
    {
        var windows = new List<(DateTime StartUtc, DateTime EndUtc)>();
        IList<ResourceSchedule> schedules;

        var productHours = await GetScheduleHoursAsync(ScheduleHourOwnerType.ProductConfig, config.Id);
        if (productHours.Count > 0)
        {
            schedules = productHours.Select(h => new ResourceSchedule
            {
                IsAvailable = h.IsAvailable,
                DayOfWeek = h.DayOfWeek,
                StartMinutes = h.StartMinutes,
                EndMinutes = h.EndMinutes
            }).ToList();
        }
        else
        {
            schedules = new List<ResourceSchedule>();
            var mappings = await GetResourceMappingsByConfigIdAsync(config.Id);
            foreach (var resourceId in mappings.Select(m => m.ResourceId).Distinct())
            {
                foreach (var schedule in await GetResourceSchedulesByResourceIdAsync(resourceId))
                    schedules.Add(schedule);
            }
        }

        var startLocal = ToStoreLocal(rangeStartUtc).Date;
        var endInstantLocal = ToStoreLocal(rangeEndUtc);
        var endLocal = endInstantLocal.TimeOfDay == TimeSpan.Zero
            ? endInstantLocal.Date
            : endInstantLocal.Date.AddDays(1);
        if (endLocal <= startLocal)
            endLocal = startLocal.AddDays(1);

        var day = startLocal;
        while (day < endLocal)
        {
            windows.AddRange(GetWindowsForDay(day, schedules));
            day = day.AddDays(1);
        }

        return windows;
    }

    private IList<(DateTime StartUtc, DateTime EndUtc)> GetWindowsForDay(
        DateTime storeLocalDate, IList<ResourceSchedule> schedules)
    {
        var windows = new List<(DateTime StartUtc, DateTime EndUtc)>();
        var localDay = DateTime.SpecifyKind(storeLocalDate.Date, DateTimeKind.Unspecified);
        var dayOfWeek = (int)localDay.DayOfWeek;

        var blocked = schedules
            .Where(s => !s.IsAvailable && MatchesDay(s, localDay, dayOfWeek))
            .ToList();

        var available = schedules
            .Where(s => s.IsAvailable && MatchesDay(s, localDay, dayOfWeek))
            .OrderBy(s => s.StartTime)
            .ToList();

        if (!available.Any())
        {
            // If this resource has weekly hours (including closed days) or a block, do not invent default hours.
            var hasConfiguredHours = schedules.Any(s => s.DayOfWeek.HasValue && !s.SpecificDateUtc.HasValue);
            if (hasConfiguredHours || blocked.Any())
                return windows;

            // Default business hours only when no schedule is configured: Mon–Sat 09:00–18:00 store local
            if (localDay.DayOfWeek != DayOfWeek.Sunday)
                available.Add(new ResourceSchedule
                {
                    IsAvailable = true,
                    DayOfWeek = dayOfWeek,
                    StartTime = TimeSpan.FromHours(9),
                    EndTime = TimeSpan.FromHours(18)
                });
        }

        foreach (var schedule in available)
        {
            var startLocal = localDay.Add(schedule.StartTime);
            var endLocal = localDay.Add(schedule.EndTime);
            if (endLocal <= startLocal)
                continue;

            // Skip fully blocked windows
            if (blocked.Any(b => localDay.Add(b.StartTime) <= startLocal && localDay.Add(b.EndTime) >= endLocal))
                continue;

            windows.Add((ToUtcFromStoreLocal(startLocal), ToUtcFromStoreLocal(endLocal)));
        }

        return windows;
    }

    private DateTime ToStoreLocal(DateTime utc)
    {
        var utcTime = utc.Kind switch
        {
            DateTimeKind.Utc => utc,
            DateTimeKind.Local => utc.ToUniversalTime(),
            _ => DateTime.SpecifyKind(utc, DateTimeKind.Utc)
        };
        return TimeZoneInfo.ConvertTimeFromUtc(utcTime, _dateTimeHelper.DefaultStoreTimeZone);
    }

    private DateTime ToUtcFromStoreLocal(DateTime storeLocal)
    {
        var unspecified = DateTime.SpecifyKind(storeLocal, DateTimeKind.Unspecified);
        return _dateTimeHelper.ConvertToUtcTime(unspecified, _dateTimeHelper.DefaultStoreTimeZone);
    }

    private string ToStoreLocalDateKey(DateTime utc)
    {
        return ToStoreLocal(utc).ToString("yyyy-MM-dd");
    }

    private static int ParseBookedQuantity(BookingOrderItemDetails booking)
    {
        if (string.IsNullOrWhiteSpace(booking.AttendeeDataJson))
            return 1;
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(booking.AttendeeDataJson);
            if (doc.RootElement.TryGetProperty("Quantity", out var qty) && qty.TryGetInt32(out var value) && value > 0)
                return value;
        }
        catch
        {
            // ignore malformed payload
        }
        return 1;
    }

    private bool MatchesDay(ResourceSchedule schedule, DateTime storeLocalDate, int dayOfWeek)
    {
        if (schedule.SpecificDateUtc.HasValue)
            return ToStoreLocal(schedule.SpecificDateUtc.Value).Date == storeLocalDate.Date;

        return schedule.DayOfWeek.HasValue && schedule.DayOfWeek.Value == dayOfWeek;
    }

    public async Task<decimal> CalculateBookingPriceAsync(int productId, DateTime startUtc, DateTime endUtc, List<int> selectedAddonIds, int quantity = 1)
    {
        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null)
            return 0;

        var config = await GetBookingProductConfigByProductIdAsync(productId);
        if (config == null)
            return product.Price * quantity;

        decimal basePrice = product.Price;
        double durationHours = Math.Max(1, (endUtc - startUtc).TotalHours);
        double durationDays = Math.Max(1, Math.Ceiling((endUtc - startUtc).TotalDays));

        // Scale base price depending on booking type
        var qty = Math.Max(1, quantity);
        decimal totalBookingPrice = config.BookingType switch
        {
            BookingType.Rental => basePrice * (decimal)durationDays * qty,
            BookingType.Accommodation => basePrice * (decimal)durationDays * qty,
            _ => basePrice * qty
        };

        // Apply Dynamic Price Rules (Surge, Flash Discounts, Duration Discounts)
        var priceRules = await GetPriceRulesByConfigIdAsync(config.Id);
        foreach (var rule in priceRules)
        {
            // Duration filter
            if (rule.MinDuration > 0 && durationDays < rule.MinDuration)
                continue;

            // Day of week filter (store-local calendar)
            if (rule.DayOfWeek.HasValue && (int)ToStoreLocal(startUtc).DayOfWeek != rule.DayOfWeek.Value)
                continue;

            // Seasonal filter
            if (rule.SeasonStartUtc.HasValue && rule.SeasonEndUtc.HasValue &&
                (startUtc < rule.SeasonStartUtc.Value || startUtc > rule.SeasonEndUtc.Value))
                continue;

            switch (rule.RuleType)
            {
                case PriceRuleType.SurchargePercent:
                    totalBookingPrice += totalBookingPrice * (rule.Value / 100m);
                    break;
                case PriceRuleType.SurchargeAmount:
                    totalBookingPrice += rule.Value;
                    break;
                case PriceRuleType.DiscountPercent:
                    totalBookingPrice -= totalBookingPrice * (rule.Value / 100m);
                    break;
                case PriceRuleType.DiscountAmount:
                    totalBookingPrice = Math.Max(0, totalBookingPrice - rule.Value);
                    break;
                case PriceRuleType.SecurityDeposit:
                    totalBookingPrice += rule.Value; // Refundable deposit added
                    break;
            }
        }

        // Add-on Extras pricing
        if (selectedAddonIds != null && selectedAddonIds.Count > 0)
        {
            var addons = await _addonExtraRepository.Table
                .Where(a => selectedAddonIds.Contains(a.Id) && a.BookingProductConfigId == config.Id)
                .ToListAsync();

            foreach (var addon in addons)
            {
                decimal addonCost = addon.BillingType switch
                {
                    AddonBillingType.PerBooking => addon.Price,
                    AddonBillingType.PerPerson => addon.Price * quantity,
                    AddonBillingType.PerDay => addon.Price * (decimal)durationDays,
                    _ => addon.Price
                };
                totalBookingPrice += addonCost;
            }
        }

        // Ticket / qty multiplier applies to the session price, not add-ons already billed per person.
        return Math.Round(totalBookingPrice, 2);
    }

    #endregion

    #region Booking Order Items

    public async Task<BookingOrderItemDetails> GetBookingOrderItemDetailsByIdAsync(int id)
    {
        return await _orderItemDetailsRepository.GetByIdAsync(id);
    }

    public async Task<BookingOrderItemDetails> GetBookingOrderItemDetailsByOrderItemIdAsync(int orderItemId)
    {
        return await _orderItemDetailsRepository.Table.FirstOrDefaultAsync(b => b.OrderItemId == orderItemId);
    }

    public async Task<IList<BookingOrderItemDetails>> GetAllBookingOrderItemsAsync(int? configId = null, DateTime? fromUtc = null, DateTime? toUtc = null, BookingStatus? status = null)
    {
        var query = _orderItemDetailsRepository.Table;

        if (configId.HasValue)
            query = query.Where(b => b.BookingProductConfigId == configId.Value);

        if (fromUtc.HasValue)
            query = query.Where(b => b.StartDateTimeUtc >= fromUtc.Value);

        if (toUtc.HasValue)
            query = query.Where(b => b.EndDateTimeUtc <= toUtc.Value);

        if (status.HasValue)
            query = query.Where(b => b.BookingStatusId == (int)status.Value);

        return await query.OrderByDescending(b => b.StartDateTimeUtc).ToListAsync();
    }

    public async Task InsertBookingOrderItemDetailsAsync(BookingOrderItemDetails details)
    {
        ArgumentNullException.ThrowIfNull(details);
        await _orderItemDetailsRepository.InsertAsync(details);
    }

    public async Task UpdateBookingOrderItemDetailsAsync(BookingOrderItemDetails details)
    {
        ArgumentNullException.ThrowIfNull(details);
        await _orderItemDetailsRepository.UpdateAsync(details);
    }

    #endregion
}
