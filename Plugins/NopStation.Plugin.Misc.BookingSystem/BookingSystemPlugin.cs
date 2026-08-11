using Nop.Core;
using Nop.Core.Domain.Cms;
using Nop.Core.Domain.ScheduleTasks;
using Nop.Services.Cms;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Plugins;
using Nop.Services.ScheduleTasks;
using Nop.Web.Framework.Infrastructure;
using NopStation.Plugin.Misc.BookingSystem.Components;
using NopStation.Plugin.Misc.Core.Services;

namespace NopStation.Plugin.Misc.BookingSystem;

/// <summary>
/// Represents the Nop-Station Booking, Rental & Appointment System plugin
/// </summary>
public class BookingSystemPlugin : BasePlugin, IMiscPlugin, INopStationPlugin, IWidgetPlugin
{
    #region Fields

    private readonly ISettingService _settingService;
    private readonly IScheduleTaskService _scheduleTaskService;
    private readonly IWebHelper _webHelper;
    private readonly WidgetSettings _widgetSettings;

    #endregion

    #region Ctor

    public BookingSystemPlugin(ISettingService settingService,
        IScheduleTaskService scheduleTaskService,
        IWebHelper webHelper,
        WidgetSettings widgetSettings)
    {
        _settingService = settingService;
        _scheduleTaskService = scheduleTaskService;
        _webHelper = webHelper;
        _widgetSettings = widgetSettings;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Gets a configuration page URL
    /// </summary>
    public override string GetConfigurationPageUrl()
    {
        return $"{_webHelper.GetStoreLocation()}Admin/BookingSystem/Configure";
    }

    /// <summary>
    /// Gets widget zones where the booking widget should be rendered
    /// </summary>
    public Task<IList<string>> GetWidgetZonesAsync()
    {
        // Sit in the product overview (next to price / add-to-cart), not below description
        return Task.FromResult<IList<string>>(new List<string>
        {
            PublicWidgetZones.ProductPriceTop
        });
    }

    /// <summary>
    /// Gets the view component type for the booking widget
    /// </summary>
    public Type GetWidgetViewComponent(string widgetZone)
    {
        return typeof(BookingWidgetViewComponent);
    }

    /// <summary>
    /// Gets a value indicating whether to hide this plugin on the widget list page in the admin area
    /// </summary>
    public bool HideInWidgetList => false;

    /// <summary>
    /// Install plugin
    /// </summary>
    public override async Task InstallAsync()
    {
        //settings
        await _settingService.SaveSettingAsync(new BookingSystemSettings
        {
            EnablePlugin = true
        });

        // activate widget
        if (!_widgetSettings.ActiveWidgetSystemNames.Contains(BookingSystemDefaults.PluginSystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Add(BookingSystemDefaults.PluginSystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }

        //schedule tasks
        await EnsureScheduleTaskAsync(BookingSystemDefaults.WaitlistProcessingTask, "Process booking waitlist (expiration & auto-promotion)", 60);
        await EnsureScheduleTaskAsync(BookingSystemDefaults.UnpaidOrderHoldReleaseTask, "Release unpaid booking holds", 60);
        await EnsureScheduleTaskAsync(BookingSystemDefaults.ICalSyncTask, "Two-way iCal calendar sync", 3600);

        await this.InstallPluginAsync();
        await base.InstallAsync();
    }

    /// <summary>
    /// Uninstall plugin
    /// </summary>
    public override async Task UninstallAsync()
    {
        await DeleteScheduleTaskAsync(BookingSystemDefaults.WaitlistProcessingTask);
        await DeleteScheduleTaskAsync(BookingSystemDefaults.UnpaidOrderHoldReleaseTask);
        await DeleteScheduleTaskAsync(BookingSystemDefaults.ICalSyncTask);

        if (_widgetSettings.ActiveWidgetSystemNames.Contains(BookingSystemDefaults.PluginSystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Remove(BookingSystemDefaults.PluginSystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }

        //settings
        await _settingService.DeleteSettingAsync<BookingSystemSettings>();

        await this.UninstallPluginAsync(new BookingSystemPermissionConfigManager());
        await base.UninstallAsync();
    }

    /// <summary>
    /// Gets plugin locale resources
    /// </summary>
    public IDictionary<string, string> GetPluginResources()
    {
        return new Dictionary<string, string>
        {
            // Menu
            ["NopStation.Plugins.BookingSystem.Admin.Menu.BookingSystem"] = "Booking System",
            ["NopStation.Plugins.BookingSystem.Admin.Menu.Configuration"] = "Configuration",
            ["NopStation.Plugins.BookingSystem.Admin.Menu.ProductConfigs"] = "Bookable Products",
            ["NopStation.Plugins.BookingSystem.Admin.Menu.Resources"] = "Resources & Staff",
            ["NopStation.Plugins.BookingSystem.Admin.Menu.PriceRules"] = "Pricing & Deposits",
            ["NopStation.Plugins.BookingSystem.Admin.Menu.AddonExtras"] = "Add-On Extras",
            ["NopStation.Plugins.BookingSystem.Admin.Menu.Waitlist"] = "Waitlist",
            ["NopStation.Plugins.BookingSystem.Admin.Menu.Scan"] = "QR Scanner",
            ["NopStation.Plugins.BookingSystem.Admin.Menu.Calendar"] = "Calendar",

            // Product configs
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Title"] = "Bookable Products",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Hint"] = "Attach booking settings to any catalog product. Only enabled configs show the booking widget on the storefront.",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.AddNew"] = "Make a product bookable",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.EditDetails"] = "Edit bookable product",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.BackToList"] = "back to bookable products",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Added"] = "The product is now bookable.",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Updated"] = "The booking configuration has been updated.",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SearchProductName"] = "Product name",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SearchBookingTypeId"] = "Booking type",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SearchEnabledId"] = "Enabled",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.ProductId"] = "Product",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.BookingTypeId"] = "Booking type",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.BookingTypeId.Hint"] = "Rental/Accommodation use day pricing. Appointment/Event use fixed (or hourly) pricing.",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.MinDuration"] = "Min duration",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.MinDuration.Hint"] = "Days for Rental/Accommodation. Hours for Appointment/Event. Use 0 for no minimum.",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.MaxDuration"] = "Max duration",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.MaxDuration.Hint"] = "Days for Rental/Accommodation. Hours for Appointment/Event. Use 0 for no maximum.",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.LeadTimeHours"] = "Lead time (hours)",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.BufferTimeMinutes"] = "Buffer after booking (minutes)",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SlotLengthMinutes"] = "Slot length (minutes)",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SlotLengthMinutes.Hint"] = "Use 60 for appointment grids. Use 0 for day-based rental/stay.",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.AvailableQuantity"] = "Available quantity",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.WaitlistEnabled"] = "Enable waitlist",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.QRCodePassEnabled"] = "Issue QR digital pass",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.Enabled"] = "Enabled",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.Enabled.Hint"] = "When enabled, the booking widget appears on this product's storefront page.",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.PrepareProductForCheckout"] = "Prepare product for checkout",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.PrepareProductForCheckout.Hint"] = "Sets rental dates for cart, disables default Add to cart / wishlist / stock / shipping (Book Now replaces them).",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SelectedResourceIds"] = "Linked resources",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SelectedResourceIds.Hint"] = "Optional rooms, equipment, or staff assigned to this bookable product.",

            // Resources
            ["NopStation.Plugins.BookingSystem.Admin.Resources.Title"] = "Resources & Staff",
            ["NopStation.Plugins.BookingSystem.Admin.Resources.AddNew"] = "Add a new resource",
            ["NopStation.Plugins.BookingSystem.Admin.Resources.EditDetails"] = "Edit resource",
            ["NopStation.Plugins.BookingSystem.Admin.Resources.BackToList"] = "back to resource list",
            ["NopStation.Plugins.BookingSystem.Admin.Resources.Added"] = "The resource has been added successfully.",
            ["NopStation.Plugins.BookingSystem.Admin.Resources.Updated"] = "The resource has been updated successfully.",
            ["NopStation.Plugins.BookingSystem.Admin.Resources.Fields.SearchName"] = "Name",
            ["NopStation.Plugins.BookingSystem.Admin.Resources.Fields.SearchResourceTypeId"] = "Type",
            ["NopStation.Plugins.BookingSystem.Admin.Resources.Fields.SearchActiveId"] = "Active",
            ["NopStation.Plugins.BookingSystem.Admin.Resources.Fields.Name"] = "Name",
            ["NopStation.Plugins.BookingSystem.Admin.Resources.Fields.ResourceTypeId"] = "Type",
            ["NopStation.Plugins.BookingSystem.Admin.Resources.Fields.Capacity"] = "Capacity",
            ["NopStation.Plugins.BookingSystem.Admin.Resources.Fields.ExternalICalUrl"] = "iCal feed URL",
            ["NopStation.Plugins.BookingSystem.Admin.Resources.Fields.Sku"] = "SKU",
            ["NopStation.Plugins.BookingSystem.Admin.Resources.Fields.Location"] = "Location",
            ["NopStation.Plugins.BookingSystem.Admin.Resources.Fields.Active"] = "Active",

            // Price rules
            ["NopStation.Plugins.BookingSystem.Admin.PriceRules.Title"] = "Pricing & Deposits",
            ["NopStation.Plugins.BookingSystem.Admin.PriceRules.AddNew"] = "Add a new price rule",
            ["NopStation.Plugins.BookingSystem.Admin.PriceRules.EditDetails"] = "Edit price rule",
            ["NopStation.Plugins.BookingSystem.Admin.PriceRules.BackToList"] = "back to price rule list",
            ["NopStation.Plugins.BookingSystem.Admin.PriceRules.Added"] = "The price rule has been added successfully.",
            ["NopStation.Plugins.BookingSystem.Admin.PriceRules.Updated"] = "The price rule has been updated successfully.",
            ["NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.SearchName"] = "Name",
            ["NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.SearchConfigId"] = "Product config",
            ["NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.SearchActiveId"] = "Active",
            ["NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.BookingProductConfigId"] = "Product config",
            ["NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.Name"] = "Name",
            ["NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.RuleTypeId"] = "Rule type",
            ["NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.Value"] = "Value",
            ["NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.MinDuration"] = "Min duration",
            ["NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.DayOfWeek"] = "Day of week",
            ["NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.DisplayOrder"] = "Display order",
            ["NopStation.Plugins.BookingSystem.Admin.PriceRules.Fields.Active"] = "Active",

            // Addon extras
            ["NopStation.Plugins.BookingSystem.Admin.AddonExtras.Title"] = "Add-On Extras",
            ["NopStation.Plugins.BookingSystem.Admin.AddonExtras.AddNew"] = "Add a new add-on",
            ["NopStation.Plugins.BookingSystem.Admin.AddonExtras.EditDetails"] = "Edit add-on",
            ["NopStation.Plugins.BookingSystem.Admin.AddonExtras.BackToList"] = "back to add-on list",
            ["NopStation.Plugins.BookingSystem.Admin.AddonExtras.Added"] = "The add-on has been added successfully.",
            ["NopStation.Plugins.BookingSystem.Admin.AddonExtras.Updated"] = "The add-on has been updated successfully.",
            ["NopStation.Plugins.BookingSystem.Admin.AddonExtras.Fields.SearchName"] = "Name",
            ["NopStation.Plugins.BookingSystem.Admin.AddonExtras.Fields.SearchConfigId"] = "Product config",
            ["NopStation.Plugins.BookingSystem.Admin.AddonExtras.Fields.BookingProductConfigId"] = "Product config",
            ["NopStation.Plugins.BookingSystem.Admin.AddonExtras.Fields.Name"] = "Name",
            ["NopStation.Plugins.BookingSystem.Admin.AddonExtras.Fields.Price"] = "Price",
            ["NopStation.Plugins.BookingSystem.Admin.AddonExtras.Fields.BillingTypeId"] = "Billing type",
            ["NopStation.Plugins.BookingSystem.Admin.AddonExtras.Fields.IsRequired"] = "Required",
            ["NopStation.Plugins.BookingSystem.Admin.AddonExtras.Fields.DisplayOrder"] = "Display order",

            // Waitlist
            ["NopStation.Plugins.BookingSystem.Admin.Waitlist.Title"] = "Waitlist",
            ["NopStation.Plugins.BookingSystem.Admin.Waitlist.Fields.SearchConfigId"] = "Product config",
            ["NopStation.Plugins.BookingSystem.Admin.Waitlist.Fields.SearchStatusId"] = "Status",
            ["NopStation.Plugins.BookingSystem.Admin.Waitlist.Fields.SearchCustomerId"] = "Customer ID",
            ["NopStation.Plugins.BookingSystem.Admin.Waitlist.Fields.CustomerId"] = "Customer ID",
            ["NopStation.Plugins.BookingSystem.Admin.Waitlist.Fields.RequestedSlot"] = "Requested slot",
            ["NopStation.Plugins.BookingSystem.Admin.Waitlist.Fields.Status"] = "Status",
            ["NopStation.Plugins.BookingSystem.Admin.Waitlist.Fields.OfferExpires"] = "Offer expires",
            ["NopStation.Plugins.BookingSystem.Admin.Waitlist.Fields.Token"] = "Reservation token",

            // Configuration
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Title"] = "Booking System - Configuration",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.GeneralSettings"] = "General settings",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.WaitlistSettings"] = "Smart waitlist settings",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.QRSettings"] = "QR code & digital pass settings",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Saved"] = "Configuration saved successfully.",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.EnablePlugin"] = "Enable plugin",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.EnablePlugin.Hint"] = "Check to enable the booking system.",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.UnpaidOrderHoldMinutes"] = "Unpaid order hold (minutes)",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.UnpaidOrderHoldMinutes.Hint"] = "Automatically release held slots if an order is unpaid after this many minutes.",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.EnableCustomerSelfReschedule"] = "Allow customer self-reschedule",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.EnableCustomerSelfReschedule.Hint"] = "Allow customers to change booking dates from their account dashboard.",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.RescheduleCutoffHours"] = "Reschedule cutoff (hours)",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.RescheduleCutoffHours.Hint"] = "Hours prior to start date/time when rescheduling is locked.",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.EnableWaitlist"] = "Enable waitlist",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.EnableWaitlist.Hint"] = "Enable the smart waitlist system site-wide.",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.MaxWaitlistEntriesPerSlot"] = "Max waitlist entries per slot",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.MaxWaitlistEntriesPerSlot.Hint"] = "Maximum queue capacity per time slot/date.",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.WaitlistNotificationTimeoutMinutes"] = "Waitlist notification timeout (minutes)",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.WaitlistNotificationTimeoutMinutes.Hint"] = "Time window given to a notified customer to complete checkout before promoting the next person.",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.AutoPromoteOnCancellation"] = "Auto-promote on cancellation",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.AutoPromoteOnCancellation.Hint"] = "Automatically send a purchase invite to the first waitlisted customer when a booking is canceled.",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.QRCodeSecretKey"] = "QR code secret key",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.QRCodeSecretKey.Hint"] = "HMAC signing key used to generate tamper-proof QR codes.",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.AllowedScannerRoles"] = "Allowed scanner roles",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.AllowedScannerRoles.Hint"] = "Comma-separated list of customer role names allowed to use the scanner.",

            // Permissions
            [$"Security.Permission.{BookingSystemPermissionProvider.MANAGE_BOOKING_SYSTEM}"] = "Admin area. Manage Nop-Station Booking System",
            [$"Security.Permission.{BookingSystemPermissionProvider.USE_QR_SCANNER}"] = "Admin area. Use Nop-Station Booking System QR scanner"
        };
    }

    #endregion

    #region Utilities

    private async Task EnsureScheduleTaskAsync(string type, string name, int seconds)
    {
        var task = await _scheduleTaskService.GetTaskByTypeAsync(type);
        if (task == null)
        {
            await _scheduleTaskService.InsertTaskAsync(new ScheduleTask
            {
                Name = name,
                Seconds = seconds,
                Type = type,
                Enabled = true,
                StopOnError = false,
                LastEnabledUtc = DateTime.UtcNow
            });
        }
    }

    private async Task DeleteScheduleTaskAsync(string type)
    {
        var task = await _scheduleTaskService.GetTaskByTypeAsync(type);
        if (task != null)
            await _scheduleTaskService.DeleteTaskAsync(task);
    }

    #endregion
}
