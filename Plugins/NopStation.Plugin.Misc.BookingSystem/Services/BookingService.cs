using Nop.Core.Domain.Catalog;
using Nop.Data;
using Nop.Services.Catalog;
using NopStation.Plugin.Misc.BookingSystem.Domains;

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
    private readonly IRepository<Product> _productRepository;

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
        IRepository<Product> productRepository)
    {
        _configRepository = configRepository;
        _resourceRepository = resourceRepository;
        _resourceMappingRepository = resourceMappingRepository;
        _resourceScheduleRepository = resourceScheduleRepository;
        _priceRuleRepository = priceRuleRepository;
        _addonExtraRepository = addonExtraRepository;
        _orderItemDetailsRepository = orderItemDetailsRepository;
        _waitlistRepository = waitlistRepository;
        _productRepository = productRepository;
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

    public async Task<IList<DateTime>> GetAvailableSlotsAsync(int productId, DateTime startDateUtc, DateTime endDateUtc)
    {
        var config = await GetBookingProductConfigByProductIdAsync(productId);
        if (config == null || !config.Enabled)
            return new List<DateTime>();

        if (endDateUtc <= startDateUtc)
            return new List<DateTime>();

        var slots = new List<DateTime>();
        var slotMinutes = config.SlotLengthMinutes > 0 ? config.SlotLengthMinutes : 1440;
        var leadTimeThreshold = DateTime.UtcNow.AddHours(config.LeadTimeHours);

        // Day-based products (rental / accommodation): one start-date candidate per operating day
        if (config.SlotLengthMinutes <= 0)
        {
            var day = DateTime.SpecifyKind(startDateUtc.Date, DateTimeKind.Utc);
            var lastDay = DateTime.SpecifyKind(endDateUtc.Date, DateTimeKind.Utc);
            while (day < lastDay)
            {
                var dayEnd = day.AddDays(1);
                if (day >= leadTimeThreshold.Date && await IsSlotAvailableAsync(productId, day, dayEnd))
                    slots.Add(day);
                day = day.AddDays(1);
            }

            return slots;
        }

        var windows = await GetWorkingWindowsAsync(config, startDateUtc, endDateUtc);
        var durationMinutes = Math.Max(
            slotMinutes,
            config.MinDuration > 0 ? config.MinDuration * 60 : slotMinutes);

        foreach (var window in windows)
        {
            var current = window.StartUtc;
            while (current.AddMinutes(durationMinutes) <= window.EndUtc)
            {
                var slotEnd = current.AddMinutes(durationMinutes);
                if (current >= leadTimeThreshold &&
                    current >= startDateUtc &&
                    current < endDateUtc &&
                    await IsSlotAvailableAsync(productId, current, slotEnd))
                {
                    slots.Add(current);
                }

                current = current.AddMinutes(slotMinutes);
            }
        }

        return slots;
    }

    public async Task<bool> IsSlotAvailableAsync(int productId, DateTime startUtc, DateTime endUtc, int quantity = 1)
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

        // Existing bookings overlapping this slot + buffer time
        var buffer = TimeSpan.FromMinutes(config.BufferTimeMinutes);
        var searchStart = startUtc.Subtract(buffer);
        var searchEnd = endUtc.Add(buffer);

        var activeBookings = await _orderItemDetailsRepository.Table
            .Where(b => b.BookingProductConfigId == config.Id
                     && b.BookingStatusId != (int)BookingStatus.Cancelled
                     && b.StartDateTimeUtc < searchEnd
                     && b.EndDateTimeUtc > searchStart)
            .CountAsync();

        var maxCapacity = config.AvailableQuantity > 0 ? config.AvailableQuantity : 1;
        if (activeBookings + quantity > maxCapacity)
            return false;

        return true;
    }

    private async Task<bool> IsWithinWorkingHoursAsync(BookingProductConfig config, DateTime startUtc, DateTime endUtc)
    {
        // Day-based bookings only need an operating day on the start date
        if (config.SlotLengthMinutes <= 0)
        {
            var dayWindows = await GetWorkingWindowsAsync(config, startUtc.Date, startUtc.Date.AddDays(1));
            return dayWindows.Any();
        }

        var windows = await GetWorkingWindowsAsync(config, startUtc.Date, endUtc.Date.AddDays(1));
        return windows.Any(w => startUtc >= w.StartUtc && endUtc <= w.EndUtc);
    }

    private async Task<IList<(DateTime StartUtc, DateTime EndUtc)>> GetWorkingWindowsAsync(
        BookingProductConfig config, DateTime rangeStartUtc, DateTime rangeEndUtc)
    {
        var windows = new List<(DateTime StartUtc, DateTime EndUtc)>();
        var mappings = await GetResourceMappingsByConfigIdAsync(config.Id);
        var resourceIds = mappings.Select(m => m.ResourceId).Distinct().ToList();

        IList<ResourceSchedule> schedules = new List<ResourceSchedule>();
        if (resourceIds.Any())
        {
            foreach (var resourceId in resourceIds)
            {
                foreach (var schedule in await GetResourceSchedulesByResourceIdAsync(resourceId))
                    schedules.Add(schedule);
            }
        }

        var day = DateTime.SpecifyKind(rangeStartUtc.Date, DateTimeKind.Utc);
        var endDay = DateTime.SpecifyKind(rangeEndUtc.Date, DateTimeKind.Utc);
        if (endDay <= day)
            endDay = day.AddDays(1);

        while (day < endDay)
        {
            var dayWindows = GetWindowsForDay(day, schedules);
            windows.AddRange(dayWindows);
            day = day.AddDays(1);
        }

        return windows;
    }

    private static IList<(DateTime StartUtc, DateTime EndUtc)> GetWindowsForDay(
        DateTime dayUtc, IList<ResourceSchedule> schedules)
    {
        var windows = new List<(DateTime StartUtc, DateTime EndUtc)>();
        var dayOfWeek = (int)dayUtc.DayOfWeek;

        var blocked = schedules
            .Where(s => !s.IsAvailable && MatchesDay(s, dayUtc, dayOfWeek))
            .ToList();

        var available = schedules
            .Where(s => s.IsAvailable && MatchesDay(s, dayUtc, dayOfWeek))
            .OrderBy(s => s.StartTime)
            .ToList();

        if (!available.Any())
        {
            // Default business hours when no schedule is configured: Mon–Sat 09:00–18:00 UTC
            if (dayUtc.DayOfWeek != DayOfWeek.Sunday)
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
            var start = dayUtc.Add(schedule.StartTime);
            var end = dayUtc.Add(schedule.EndTime);
            if (end <= start)
                continue;

            // Skip fully blocked windows
            if (blocked.Any(b => dayUtc.Add(b.StartTime) <= start && dayUtc.Add(b.EndTime) >= end))
                continue;

            windows.Add((start, end));
        }

        return windows;
    }

    private static bool MatchesDay(ResourceSchedule schedule, DateTime dayUtc, int dayOfWeek)
    {
        if (schedule.SpecificDateUtc.HasValue)
            return schedule.SpecificDateUtc.Value.Date == dayUtc.Date;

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
        decimal totalBookingPrice = config.BookingType switch
        {
            BookingType.Rental => basePrice * (decimal)durationDays,
            BookingType.Accommodation => basePrice * (decimal)durationDays,
            _ => basePrice
        };

        // Apply Dynamic Price Rules (Surge, Flash Discounts, Duration Discounts)
        var priceRules = await GetPriceRulesByConfigIdAsync(config.Id);
        foreach (var rule in priceRules)
        {
            // Duration filter
            if (rule.MinDuration > 0 && durationDays < rule.MinDuration)
                continue;

            // Day of week filter
            if (rule.DayOfWeek.HasValue && (int)startUtc.DayOfWeek != rule.DayOfWeek.Value)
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

        return Math.Round(totalBookingPrice * quantity, 2);
    }

    #endregion

    #region Booking Order Items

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
