using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core.Domain.Catalog;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Models.Extensions;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Mvc.Filters;
using NopStation.Plugin.Misc.BookingSystem.Areas.Admin.Models;
using NopStation.Plugin.Misc.BookingSystem.Domains;
using NopStation.Plugin.Misc.BookingSystem.Services;

namespace NopStation.Plugin.Misc.BookingSystem.Areas.Admin.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
public class BookingSystemAdminController : BasePluginController
{
    #region Fields

    private readonly BookingSystemSettings _settings;
    private readonly ISettingService _settingService;
    private readonly IBookingService _bookingService;
    private readonly IWaitlistService _waitlistService;
    private readonly IQRScanService _qrScanService;
    private readonly IProductService _productService;
    private readonly IOrderService _orderService;
    private readonly ICustomerService _customerService;
    private readonly IPermissionService _permissionService;
    private readonly INotificationService _notificationService;
    private readonly ILocalizationService _localizationService;

    private static readonly string ViewRoot = "~/Plugins/NopStation.Plugin.Misc.BookingSystem/Areas/Admin/Views/BookingSystem/";

    #endregion

    #region Ctor

    public BookingSystemAdminController(
        BookingSystemSettings settings,
        ISettingService settingService,
        IBookingService bookingService,
        IWaitlistService waitlistService,
        IQRScanService qrScanService,
        IProductService productService,
        IOrderService orderService,
        ICustomerService customerService,
        IPermissionService permissionService,
        INotificationService notificationService,
        ILocalizationService localizationService)
    {
        _settings = settings;
        _settingService = settingService;
        _bookingService = bookingService;
        _waitlistService = waitlistService;
        _qrScanService = qrScanService;
        _productService = productService;
        _orderService = orderService;
        _customerService = customerService;
        _permissionService = permissionService;
        _notificationService = notificationService;
        _localizationService = localizationService;
    }

    #endregion

    #region Utilities

    private async Task<bool> CanManageAsync()
        => await _permissionService.AuthorizeAsync(BookingSystemPermissionProvider.MANAGE_BOOKING_SYSTEM);

    private async Task<IList<SelectListItem>> PrepareConfigOptionsAsync(int selectedId = 0, bool withAll = true)
    {
        var items = new List<SelectListItem>();
        if (withAll)
            items.Add(new SelectListItem { Text = await _localizationService.GetResourceAsync("Admin.Common.All"), Value = "0" });

        var configs = await _bookingService.GetAllBookingProductConfigsAsync();
        foreach (var c in configs)
        {
            var product = await _productService.GetProductByIdAsync(c.ProductId);
            var name = product?.Name ?? $"Product {c.ProductId}";
            items.Add(new SelectListItem
            {
                Text = $"{name} (Config #{c.Id})",
                Value = c.Id.ToString(),
                Selected = c.Id == selectedId
            });
        }
        return items;
    }

    private async Task<IList<SelectListItem>> PrepareResourceOptionsAsync(int selectedId = 0)
    {
        var noneText = await _localizationService.GetResourceAsync(
            "NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SelectedResourceId.None");
        if (string.IsNullOrWhiteSpace(noneText) || noneText.StartsWith("NopStation.Plugins.BookingSystem.", StringComparison.Ordinal))
            noneText = "None";

        var items = new List<SelectListItem>
        {
            new() { Text = noneText, Value = "0", Selected = selectedId <= 0 }
        };

        var resources = await _bookingService.GetAllResourcesAsync();
        items.AddRange(resources
            .Where(r => r.Active)
            .OrderBy(r => r.Name)
            .Select(r => new SelectListItem
            {
                Text = $"{r.Name} ({r.ResourceType})",
                Value = r.Id.ToString(),
                Selected = r.Id == selectedId
            }));
        return items;
    }

    private static bool _cartHoldTimerLocalesEnsured;

    private async Task PrepareProductConfigModelAsync(ProductConfigModel model)
    {
        await EnsureCartHoldTimerLocaleResourcesAsync();
        if (model.ProductId > 0 && string.IsNullOrWhiteSpace(model.ProductName))
        {
            var product = await _productService.GetProductByIdAsync(model.ProductId);
            model.ProductName = product?.Name;
        }

        model.AvailableBookingTypes = EnumOptions<BookingType>(model.BookingTypeId);
        model.AvailableResources = await PrepareResourceOptionsAsync(model.SelectedResourceId);
        model.AvailableSchedulePresets = await PrepareSchedulePresetOptionsAsync(model.CopySchedulePresetId);
        if (model.WeeklyHours == null || model.WeeklyHours.Count == 0)
            model.WeeklyHours = await LoadProductWeeklyHoursAsync(model.Id, model.SelectedResourceId);
    }

    private async Task<IList<SelectListItem>> PrepareSchedulePresetOptionsAsync(int selectedId = 0)
    {
        var noneText = await _localizationService.GetResourceAsync(
            "NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.CopySchedulePresetId.None");
        if (string.IsNullOrWhiteSpace(noneText) || noneText.StartsWith("NopStation.Plugins.BookingSystem.", StringComparison.Ordinal))
            noneText = "Choose a shortcut";

        var items = new List<SelectListItem>
        {
            new() { Text = noneText, Value = "0", Selected = selectedId <= 0 }
        };

        var presets = await _bookingService.GetAllSchedulePresetsAsync();
        items.AddRange(presets.Select(p => new SelectListItem
        {
            Text = p.Name,
            Value = p.Id.ToString(),
            Selected = p.Id == selectedId
        }));
        return items;
    }

    private async Task EnsureCartHoldTimerLocaleResourcesAsync()
    {
        if (_cartHoldTimerLocalesEnsured)
            return;

        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.EnableCartHoldTimer"] = "Show cart hold timer",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.EnableCartHoldTimer.Hint"] = "When enabled, adding this item to the cart starts a countdown and holds the slot. Turn off if this product should not reserve inventory or expire in the cart.",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.EnableCartHoldTimer"] = "Enable cart hold timers",
            ["NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.EnableCartHoldTimer.Hint"] = "Store-wide switch. When off, no booking shows a countdown or holds inventory until the order is placed. Individual products can also turn the timer off.",
            ["NopStation.Plugins.BookingSystem.Cart.Added"] = "Added to your cart.",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.ProductId.Choose"] = "Choose a product",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.ProductId.None"] = "No product selected",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.ProductId.Hint"] = "Search and choose the catalog product this booking configuration belongs to.",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SelectedResourceId"] = "Linked resource",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SelectedResourceId.Hint"] = "Optional staff, room, or equipment this product uses. Days and times are set on this product below; use a shortcut to copy hours quickly.",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SelectedResourceId.None"] = "None",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.WeeklyHours"] = "Days and times",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.WeeklyHours.Hint"] = "Open days and hours for this product. Closed weekdays are not offered on the storefront calendar.",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.CopySchedulePresetId"] = "Copy from shortcut",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.CopySchedulePresetId.Hint"] = "Reusable week pattern. Create shortcuts under Booking System → Schedule shortcuts.",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.CopySchedulePresetId.None"] = "Choose a shortcut",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.CopyScheduleResourceId"] = "Copy from resource",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.CopyScheduleResourceId.Hint"] = "Fill this product's hours from a staff or room schedule, then adjust as needed.",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.ApplyScheduleShortcut"] = "Apply",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.ApplyScheduleShortcut.Required"] = "Choose a shortcut or a resource first.",
            ["NopStation.Plugins.BookingSystem.Admin.SchedulePresets.Title"] = "Schedule shortcuts",
            ["NopStation.Plugins.BookingSystem.Admin.SchedulePresets.Hint"] = "Reusable day and time patterns you can apply to any bookable product.",
            ["NopStation.Plugins.BookingSystem.Admin.SchedulePresets.AddNew"] = "Add a shortcut",
            ["NopStation.Plugins.BookingSystem.Admin.SchedulePresets.EditDetails"] = "Edit shortcut",
            ["NopStation.Plugins.BookingSystem.Admin.SchedulePresets.BackToList"] = "back to schedule shortcuts",
            ["NopStation.Plugins.BookingSystem.Admin.SchedulePresets.Added"] = "The schedule shortcut has been added.",
            ["NopStation.Plugins.BookingSystem.Admin.SchedulePresets.Updated"] = "The schedule shortcut has been updated.",
            ["NopStation.Plugins.BookingSystem.Admin.SchedulePresets.Fields.Name"] = "Name",
            ["NopStation.Plugins.BookingSystem.Admin.SchedulePresets.Fields.Name.Hint"] = "Example: Weekdays 9–6, Weekend only.",
            ["NopStation.Plugins.BookingSystem.Admin.SchedulePresets.Fields.DisplayOrder"] = "Display order",
            ["NopStation.Plugins.BookingSystem.Admin.SchedulePresets.Fields.WeeklyHours"] = "Days and times",
            ["NopStation.Plugins.BookingSystem.Admin.SchedulePresets.Fields.WeeklyHours.Hint"] = "Hours copied onto a product when this shortcut is applied.",
            ["NopStation.Plugins.BookingSystem.Admin.Menu.SchedulePresets"] = "Schedule shortcuts",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SelectedResourceId.None"] = "None",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.LeadTimeHours.Hint"] = "Minimum hours of notice required before a booking can start.",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.BufferTimeMinutes.Hint"] = "Minutes blocked after each booking for prep or cleaning.",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.WaitlistEnabled.Hint"] = "Allow customers to join a waitlist when this product is fully booked.",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.QRCodePassEnabled.Hint"] = "Issue a QR digital pass after a paid booking.",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Block.Product"] = "Product",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Block.Resource"] = "Linked resource",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Block.Schedule"] = "Schedule",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Block.Availability"] = "Availability",
            ["NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Block.Checkout"] = "Checkout"
        });
        _cartHoldTimerLocalesEnsured = true;
    }

    private async Task SyncResourceMappingsAsync(int configId, int resourceId)
    {
        var existing = await _bookingService.GetResourceMappingsByConfigIdAsync(configId);
        if (resourceId <= 0)
        {
            foreach (var mapping in existing)
                await _bookingService.DeleteResourceMappingAsync(mapping);
            return;
        }

        var keep = existing.FirstOrDefault(m => m.ResourceId == resourceId);
        foreach (var mapping in existing.Where(m => m.ResourceId != resourceId).ToList())
            await _bookingService.DeleteResourceMappingAsync(mapping);

        if (keep == null)
        {
            await _bookingService.InsertResourceMappingAsync(new BookingResourceMapping
            {
                BookingProductConfigId = configId,
                ResourceId = resourceId
            });
        }
    }

    private async Task PrepareProductForBookingCheckoutAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
            return;

        var changed = false;

        // Rental flag is required so cart/order can store start/end; UI datepickers are hidden by the booking widget
        if (!product.IsRental)
        {
            product.IsRental = true;
            changed = true;
        }

        // Keep DisableBuyButton off — nopCommerce also blocks cart/checkout when it is true.
        // The storefront hides the default Add to cart UI via CSS on bookable products.
        if (product.DisableBuyButton)
        {
            product.DisableBuyButton = false;
            changed = true;
        }

        if (!product.DisableWishlistButton)
        {
            product.DisableWishlistButton = true;
            changed = true;
        }

        if (product.IsShipEnabled)
        {
            product.IsShipEnabled = false;
            product.IsFreeShipping = true;
            changed = true;
        }

        if (product.DisplayStockAvailability)
        {
            product.DisplayStockAvailability = false;
            changed = true;
        }

        if (product.DisplayStockQuantity)
        {
            product.DisplayStockQuantity = false;
            changed = true;
        }

        if (product.OrderMinimumQuantity != 1)
        {
            product.OrderMinimumQuantity = 1;
            changed = true;
        }

        // Events may sell multiple seats; other types are single-unit bookings
        var config = await _bookingService.GetBookingProductConfigByProductIdAsync(productId);
        var maxQty = config?.BookingType == BookingType.Event
            ? Math.Max(1, config.AvailableQuantity > 0 ? config.AvailableQuantity : 1)
            : 1;
        if (product.OrderMaximumQuantity != maxQty)
        {
            product.OrderMaximumQuantity = maxQty;
            changed = true;
        }

        // Customer-entered unit price carries add-on extras into the cart line total
        if (!product.CustomerEntersPrice)
        {
            product.CustomerEntersPrice = true;
            changed = true;
        }

        if (product.MinimumCustomerEnteredPrice != decimal.Zero)
        {
            product.MinimumCustomerEnteredPrice = decimal.Zero;
            changed = true;
        }

        if (product.MaximumCustomerEnteredPrice < 1_000_000m)
        {
            product.MaximumCustomerEnteredPrice = 1_000_000m;
            changed = true;
        }

        if (changed)
            await _productService.UpdateProductAsync(product);
    }

    private static IList<SelectListItem> EnumOptions<TEnum>(int selectedId = 0) where TEnum : Enum
        => Enum.GetValues(typeof(TEnum)).Cast<TEnum>().Select(v => new SelectListItem
        {
            Text = v.ToString(),
            Value = Convert.ToInt32(v).ToString(),
            Selected = Convert.ToInt32(v) == selectedId
        }).ToList();

    private static IList<WeeklyScheduleRowModel> DefaultWeeklyHours()
    {
        var names = new[] { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
        return names.Select((name, i) => new WeeklyScheduleRowModel
        {
            DayOfWeek = i,
            DayName = name,
            IsOpen = i is >= 1 and <= 6,
            StartTime = "09:00",
            EndTime = "18:00"
        }).ToList();
    }

    private async Task<IList<WeeklyScheduleRowModel>> LoadWeeklyHoursAsync(int resourceId)
    {
        var rows = DefaultWeeklyHours();
        var schedules = await _bookingService.GetResourceSchedulesByResourceIdAsync(resourceId);
        var weekly = schedules.Where(s => s.DayOfWeek.HasValue && !s.SpecificDateUtc.HasValue).ToList();
        if (!weekly.Any())
            return rows;

        foreach (var row in rows)
        {
            var match = weekly.FirstOrDefault(s => s.DayOfWeek == row.DayOfWeek && s.IsAvailable);
            if (match != null)
            {
                row.IsOpen = true;
                row.StartTime = TimeSpan.FromMinutes(match.StartMinutes).ToString(@"hh\:mm");
                row.EndTime = TimeSpan.FromMinutes(match.EndMinutes).ToString(@"hh\:mm");
            }
            else
            {
                row.IsOpen = false;
            }
        }

        return rows;
    }

    private async Task SaveWeeklyHoursAsync(int resourceId, IList<WeeklyScheduleRowModel> rows)
    {
        if (rows == null)
            return;

        var existing = (await _bookingService.GetResourceSchedulesByResourceIdAsync(resourceId))
            .Where(s => s.DayOfWeek.HasValue && !s.SpecificDateUtc.HasValue)
            .ToList();
        foreach (var schedule in existing)
            await _bookingService.DeleteResourceScheduleAsync(schedule);

        foreach (var row in rows)
        {
            if (!row.IsOpen)
            {
                await _bookingService.InsertResourceScheduleAsync(new ResourceSchedule
                {
                    ResourceId = resourceId,
                    IsAvailable = false,
                    DayOfWeek = row.DayOfWeek,
                    StartMinutes = 0,
                    EndMinutes = 24 * 60
                });
                continue;
            }

            if (!TimeSpan.TryParse(row.StartTime, CultureInfo.InvariantCulture, out var start))
                start = TimeSpan.FromHours(9);
            if (!TimeSpan.TryParse(row.EndTime, CultureInfo.InvariantCulture, out var end))
                end = TimeSpan.FromHours(18);
            if (end <= start)
                continue;

            await _bookingService.InsertResourceScheduleAsync(new ResourceSchedule
            {
                ResourceId = resourceId,
                IsAvailable = true,
                DayOfWeek = row.DayOfWeek,
                StartMinutes = (int)start.TotalMinutes,
                EndMinutes = (int)end.TotalMinutes
            });
        }
    }

    private static IList<BookingScheduleHour> ToScheduleHours(IList<WeeklyScheduleRowModel> rows)
    {
        var hours = new List<BookingScheduleHour>();
        if (rows == null)
            return hours;

        foreach (var row in rows)
        {
            if (!row.IsOpen)
            {
                hours.Add(new BookingScheduleHour
                {
                    IsAvailable = false,
                    DayOfWeek = row.DayOfWeek,
                    StartMinutes = 0,
                    EndMinutes = 24 * 60
                });
                continue;
            }

            if (!TimeSpan.TryParse(row.StartTime, CultureInfo.InvariantCulture, out var start))
                start = TimeSpan.FromHours(9);
            if (!TimeSpan.TryParse(row.EndTime, CultureInfo.InvariantCulture, out var end))
                end = TimeSpan.FromHours(18);
            if (end <= start)
                continue;

            hours.Add(new BookingScheduleHour
            {
                IsAvailable = true,
                DayOfWeek = row.DayOfWeek,
                StartMinutes = (int)start.TotalMinutes,
                EndMinutes = (int)end.TotalMinutes
            });
        }

        return hours;
    }

    private static IList<WeeklyScheduleRowModel> ToWeeklyRows(IList<BookingScheduleHour> hours)
    {
        var rows = DefaultWeeklyHours();
        if (hours == null || hours.Count == 0)
            return rows;

        foreach (var row in rows)
        {
            var match = hours.FirstOrDefault(h => h.DayOfWeek == row.DayOfWeek && h.IsAvailable);
            if (match != null)
            {
                row.IsOpen = true;
                row.StartTime = TimeSpan.FromMinutes(match.StartMinutes).ToString(@"hh\:mm");
                row.EndTime = TimeSpan.FromMinutes(match.EndMinutes).ToString(@"hh\:mm");
            }
            else
            {
                row.IsOpen = false;
            }
        }

        return rows;
    }

    private async Task<IList<WeeklyScheduleRowModel>> LoadProductWeeklyHoursAsync(int configId, int resourceId)
    {
        if (configId > 0)
        {
            var hours = await _bookingService.GetScheduleHoursAsync(ScheduleHourOwnerType.ProductConfig, configId);
            if (hours.Count > 0)
                return ToWeeklyRows(hours);
        }

        if (resourceId > 0)
            return await LoadWeeklyHoursAsync(resourceId);

        return DefaultWeeklyHours();
    }

    private async Task SaveOwnerHoursAsync(ScheduleHourOwnerType ownerType, int ownerId, IList<WeeklyScheduleRowModel> rows)
    {
        await _bookingService.ReplaceScheduleHoursAsync(ownerType, ownerId, ToScheduleHours(rows));
    }

    private static string CalendarColor(BookingStatus status, BookingType type) => (status, type) switch
    {
        (BookingStatus.Cancelled, _) => "#94a3b8",
        (BookingStatus.NoShow, _) => "#f43f5e",
        (_, BookingType.Accommodation) => "#0f766e",
        (_, BookingType.Event) => "#7c3aed",
        (_, BookingType.Appointment) => "#0369a1",
        (_, BookingType.Rental) => "#c2410c",
        _ => "#0f766e"
    };

    #endregion

    #region Product configs

    public async Task<IActionResult> ProductConfigs()
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var model = new ProductConfigSearchModel();
        model.SetGridPageSize();
        model.AvailableBookingTypes = new List<SelectListItem>
        {
            new() { Text = await _localizationService.GetResourceAsync("Admin.Common.All"), Value = "0" }
        };
        foreach (var item in EnumOptions<BookingType>())
            model.AvailableBookingTypes.Add(item);
        model.AvailableEnabledOptions = new List<SelectListItem>
        {
            new() { Text = await _localizationService.GetResourceAsync("Admin.Common.All"), Value = "0" },
            new() { Text = "Enabled", Value = "1" },
            new() { Text = "Disabled", Value = "2" }
        };

        return View(ViewRoot + "ProductConfigs.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> ProductConfigList(ProductConfigSearchModel searchModel)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var configs = await _bookingService.GetAllBookingProductConfigsAsync();
        if (searchModel.SearchBookingTypeId > 0)
            configs = configs.Where(c => c.BookingTypeId == searchModel.SearchBookingTypeId).ToList();
        if (searchModel.SearchEnabledId == 1)
            configs = configs.Where(c => c.Enabled).ToList();
        else if (searchModel.SearchEnabledId == 2)
            configs = configs.Where(c => !c.Enabled).ToList();

        var rows = new List<ProductConfigModel>();
        foreach (var c in configs)
        {
            var product = await _productService.GetProductByIdAsync(c.ProductId);
            var productName = product?.Name ?? $"Product #{c.ProductId}";
            if (!string.IsNullOrWhiteSpace(searchModel.SearchProductName) &&
                productName.IndexOf(searchModel.SearchProductName, StringComparison.InvariantCultureIgnoreCase) < 0)
                continue;

            var mappings = await _bookingService.GetResourceMappingsByConfigIdAsync(c.Id);
            var resourceNames = new List<string>();
            foreach (var m in mappings)
            {
                var resource = await _bookingService.GetResourceByIdAsync(m.ResourceId);
                if (resource != null)
                    resourceNames.Add(resource.Name);
            }

            rows.Add(new ProductConfigModel
            {
                Id = c.Id,
                ProductId = c.ProductId,
                ProductName = productName,
                BookingTypeId = c.BookingTypeId,
                BookingTypeName = c.BookingType.ToString(),
                MinDuration = c.MinDuration,
                MaxDuration = c.MaxDuration,
                LeadTimeHours = c.LeadTimeHours,
                AvailableQuantity = c.AvailableQuantity,
                WaitlistEnabled = c.WaitlistEnabled,
                QRCodePassEnabled = c.QRCodePassEnabled,
                EnableCartHoldTimer = c.EnableCartHoldTimer,
                Enabled = c.Enabled,
                MappedResourceNames = string.Join(", ", resourceNames)
            });
        }

        var paged = rows.ToPagedList(searchModel);
        var model = new ProductConfigListModel().PrepareToGrid(searchModel, paged, () => paged);
        return Json(model);
    }

    public async Task<IActionResult> ProductConfigCreate()
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var model = new ProductConfigModel
        {
            Enabled = true,
            QRCodePassEnabled = true,
            EnableCartHoldTimer = true,
            AvailableQuantity = 1,
            MinDuration = 1,
            PrepareProductForCheckout = true,
            BookingTypeId = (int)BookingType.Appointment
        };
        await PrepareProductConfigModelAsync(model);
        return View(ViewRoot + "ProductConfigCreate.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> ProductConfigCreate(ProductConfigModel model)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var product = await _productService.GetProductByIdAsync(model.ProductId);
        if (product == null || product.Deleted)
            ModelState.AddModelError(nameof(model.ProductId), "Please select a valid product.");

        var existing = await _bookingService.GetBookingProductConfigByProductIdAsync(model.ProductId);
        if (existing != null)
            ModelState.AddModelError(nameof(model.ProductId), "This product already has a booking configuration. Edit the existing one instead.");

        if (ModelState.IsValid)
        {
            var config = new BookingProductConfig
            {
                ProductId = model.ProductId,
                BookingTypeId = model.BookingTypeId,
                MinDuration = model.MinDuration,
                MaxDuration = model.MaxDuration,
                LeadTimeHours = model.LeadTimeHours,
                BufferTimeMinutes = model.BufferTimeMinutes,
                SlotLengthMinutes = model.SlotLengthMinutes,
                AvailableQuantity = model.AvailableQuantity,
                WaitlistEnabled = model.WaitlistEnabled,
                QRCodePassEnabled = model.QRCodePassEnabled,
                EnableCartHoldTimer = model.EnableCartHoldTimer,
                Enabled = model.Enabled
            };
            await _bookingService.InsertBookingProductConfigAsync(config);
            await SyncResourceMappingsAsync(config.Id, model.SelectedResourceId);
            await SaveOwnerHoursAsync(ScheduleHourOwnerType.ProductConfig, config.Id, model.WeeklyHours);

            if (model.PrepareProductForCheckout)
                await PrepareProductForBookingCheckoutAsync(config.ProductId);

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Added"));
            return RedirectToAction(nameof(ProductConfigs));
        }

        await PrepareProductConfigModelAsync(model);
        return View(ViewRoot + "ProductConfigCreate.cshtml", model);
    }

    public async Task<IActionResult> ProductConfigEdit(int id)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var config = await _bookingService.GetBookingProductConfigByIdAsync(id);
        if (config == null)
            return RedirectToAction(nameof(ProductConfigs));

        var product = await _productService.GetProductByIdAsync(config.ProductId);
        var mappings = await _bookingService.GetResourceMappingsByConfigIdAsync(config.Id);
        var model = new ProductConfigModel
        {
            Id = config.Id,
            ProductId = config.ProductId,
            ProductName = product?.Name,
            BookingTypeId = config.BookingTypeId,
            MinDuration = config.MinDuration,
            MaxDuration = config.MaxDuration,
            LeadTimeHours = config.LeadTimeHours,
            BufferTimeMinutes = config.BufferTimeMinutes,
            SlotLengthMinutes = config.SlotLengthMinutes,
            AvailableQuantity = config.AvailableQuantity,
            WaitlistEnabled = config.WaitlistEnabled,
            QRCodePassEnabled = config.QRCodePassEnabled,
            EnableCartHoldTimer = config.EnableCartHoldTimer,
            Enabled = config.Enabled,
            PrepareProductForCheckout = true,
            SelectedResourceId = mappings.FirstOrDefault()?.ResourceId ?? 0
        };
        await PrepareProductConfigModelAsync(model);
        return View(ViewRoot + "ProductConfigEdit.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> ProductConfigEdit(ProductConfigModel model)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var config = await _bookingService.GetBookingProductConfigByIdAsync(model.Id);
        if (config == null)
            return RedirectToAction(nameof(ProductConfigs));

        var product = await _productService.GetProductByIdAsync(model.ProductId);
        if (product == null || product.Deleted)
            ModelState.AddModelError(nameof(model.ProductId), "Please select a valid product.");

        var other = await _bookingService.GetBookingProductConfigByProductIdAsync(model.ProductId);
        if (other != null && other.Id != config.Id)
            ModelState.AddModelError(nameof(model.ProductId), "Another booking configuration already uses this product.");

        if (ModelState.IsValid)
        {
            config.ProductId = model.ProductId;
            config.BookingTypeId = model.BookingTypeId;
            config.MinDuration = model.MinDuration;
            config.MaxDuration = model.MaxDuration;
            config.LeadTimeHours = model.LeadTimeHours;
            config.BufferTimeMinutes = model.BufferTimeMinutes;
            config.SlotLengthMinutes = model.SlotLengthMinutes;
            config.AvailableQuantity = model.AvailableQuantity;
            config.WaitlistEnabled = model.WaitlistEnabled;
            config.QRCodePassEnabled = model.QRCodePassEnabled;
            config.EnableCartHoldTimer = model.EnableCartHoldTimer;
            config.Enabled = model.Enabled;
            await _bookingService.UpdateBookingProductConfigAsync(config);
            await SyncResourceMappingsAsync(config.Id, model.SelectedResourceId);
            await SaveOwnerHoursAsync(ScheduleHourOwnerType.ProductConfig, config.Id, model.WeeklyHours);

            if (model.PrepareProductForCheckout)
                await PrepareProductForBookingCheckoutAsync(config.ProductId);

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Updated"));
            return RedirectToAction(nameof(ProductConfigs));
        }

        await PrepareProductConfigModelAsync(model);
        return View(ViewRoot + "ProductConfigEdit.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> ProductConfigDelete(int id)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var config = await _bookingService.GetBookingProductConfigByIdAsync(id);
        if (config != null)
        {
            var mappings = await _bookingService.GetResourceMappingsByConfigIdAsync(config.Id);
            foreach (var mapping in mappings)
                await _bookingService.DeleteResourceMappingAsync(mapping);

            await _bookingService.DeleteBookingProductConfigAsync(config);
        }

        return new NullJsonResult();
    }

    [HttpGet]
    public async Task<IActionResult> ScheduleHoursJson(int presetId = 0, int resourceId = 0)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        IList<WeeklyScheduleRowModel> rows;
        if (presetId > 0)
        {
            var hours = await _bookingService.GetScheduleHoursAsync(ScheduleHourOwnerType.Preset, presetId);
            rows = ToWeeklyRows(hours);
        }
        else if (resourceId > 0)
        {
            rows = await LoadWeeklyHoursAsync(resourceId);
        }
        else
        {
            rows = DefaultWeeklyHours();
        }

        return Json(new
        {
            hours = rows.Select(r => new
            {
                dayOfWeek = r.DayOfWeek,
                isOpen = r.IsOpen,
                startTime = r.StartTime,
                endTime = r.EndTime
            })
        });
    }

    #endregion

    #region Schedule presets

    public async Task<IActionResult> SchedulePresets()
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var model = new SchedulePresetSearchModel();
        model.SetGridPageSize();
        return View(ViewRoot + "SchedulePresets.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> SchedulePresetList(SchedulePresetSearchModel searchModel)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var presets = await _bookingService.GetAllSchedulePresetsAsync();
        var paged = presets.ToPagedList(searchModel);
        var model = new SchedulePresetListModel().PrepareToGrid(searchModel, paged, () => paged.Select(p => new SchedulePresetModel
        {
            Id = p.Id,
            Name = p.Name,
            DisplayOrder = p.DisplayOrder
        }));
        return Json(model);
    }

    public async Task<IActionResult> SchedulePresetCreate()
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var model = new SchedulePresetModel
        {
            WeeklyHours = DefaultWeeklyHours()
        };
        return View(ViewRoot + "SchedulePresetCreate.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> SchedulePresetCreate(SchedulePresetModel model)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        if (ModelState.IsValid)
        {
            var preset = new BookingSchedulePreset
            {
                Name = model.Name?.Trim(),
                DisplayOrder = model.DisplayOrder
            };
            await _bookingService.InsertSchedulePresetAsync(preset);
            await SaveOwnerHoursAsync(ScheduleHourOwnerType.Preset, preset.Id, model.WeeklyHours);
            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.SchedulePresets.Added"));
            return RedirectToAction(nameof(SchedulePresets));
        }

        model.WeeklyHours ??= DefaultWeeklyHours();
        return View(ViewRoot + "SchedulePresetCreate.cshtml", model);
    }

    public async Task<IActionResult> SchedulePresetEdit(int id)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var preset = await _bookingService.GetSchedulePresetByIdAsync(id);
        if (preset == null)
            return RedirectToAction(nameof(SchedulePresets));

        var hours = await _bookingService.GetScheduleHoursAsync(ScheduleHourOwnerType.Preset, preset.Id);
        var model = new SchedulePresetModel
        {
            Id = preset.Id,
            Name = preset.Name,
            DisplayOrder = preset.DisplayOrder,
            WeeklyHours = ToWeeklyRows(hours)
        };
        return View(ViewRoot + "SchedulePresetEdit.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> SchedulePresetEdit(SchedulePresetModel model)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var preset = await _bookingService.GetSchedulePresetByIdAsync(model.Id);
        if (preset == null)
            return RedirectToAction(nameof(SchedulePresets));

        if (ModelState.IsValid)
        {
            preset.Name = model.Name?.Trim();
            preset.DisplayOrder = model.DisplayOrder;
            await _bookingService.UpdateSchedulePresetAsync(preset);
            await SaveOwnerHoursAsync(ScheduleHourOwnerType.Preset, preset.Id, model.WeeklyHours);
            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.SchedulePresets.Updated"));
            return RedirectToAction(nameof(SchedulePresets));
        }

        model.WeeklyHours ??= DefaultWeeklyHours();
        return View(ViewRoot + "SchedulePresetEdit.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> SchedulePresetDelete(int id)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var preset = await _bookingService.GetSchedulePresetByIdAsync(id);
        if (preset != null)
            await _bookingService.DeleteSchedulePresetAsync(preset);

        return new NullJsonResult();
    }

    #endregion

    #region Product picker

    public async Task<IActionResult> ProductAddPopup()
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var model = new BookingProductSelectSearchModel();
        model.SetPopupGridPageSize();
        return View(ViewRoot + "ProductAddPopup.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> ProductAddPopupList(BookingProductSelectSearchModel searchModel)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var products = await _productService.SearchProductsAsync(
            showHidden: true,
            keywords: searchModel.SearchProductName,
            pageIndex: searchModel.Page - 1,
            pageSize: searchModel.PageSize,
            orderBy: ProductSortingEnum.NameAsc);

        var model = new BookingProductSelectListModel().PrepareToGrid(searchModel, products, () =>
            products.Select(p => new BookingProductSelectModel
            {
                Id = p.Id,
                Name = p.Name,
                Published = p.Published
            }).ToList());

        return Json(model);
    }

    [HttpPost]
    [FormValueRequired("save")]
    public async Task<IActionResult> ProductAddPopup(BookingProductSelectSearchModel model)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var product = await _productService.GetProductByIdAsync(model.SelectedProductId);
        if (product == null || product.Deleted)
            return Content("Cannot load a product");

        ViewBag.RefreshPage = true;
        ViewBag.productId = product.Id;
        ViewBag.productName = product.Name;

        return View(ViewRoot + "ProductAddPopup.cshtml", new BookingProductSelectSearchModel());
    }

    #endregion

    #region Configuration

    public async Task<IActionResult> Configure()
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var model = new ConfigurationModel
        {
            EnablePlugin = _settings.EnablePlugin,
            UnpaidOrderHoldMinutes = _settings.UnpaidOrderHoldMinutes,
            CartHoldMinutes = _settings.CartHoldMinutes,
            EnableCartHoldTimer = _settings.EnableCartHoldTimer,
            ShowBookedTimeSlots = _settings.ShowBookedTimeSlots,
            EnableCustomerSelfReschedule = _settings.EnableCustomerSelfReschedule,
            RescheduleCutoffHours = _settings.RescheduleCutoffHours,
            EnableWaitlist = _settings.EnableWaitlist,
            MaxWaitlistEntriesPerSlot = _settings.MaxWaitlistEntriesPerSlot,
            WaitlistNotificationTimeoutMinutes = _settings.WaitlistNotificationTimeoutMinutes,
            AutoPromoteOnCancellation = _settings.AutoPromoteOnCancellation,
            QRCodeSecretKey = _settings.QRCodeSecretKey,
            AllowedScannerRoles = _settings.AllowedScannerRoles
        };

        await EnsureCartHoldTimerLocaleResourcesAsync();

        return View(ViewRoot + "Configure.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        if (!ModelState.IsValid)
            return await Configure();

        _settings.EnablePlugin = model.EnablePlugin;
        _settings.UnpaidOrderHoldMinutes = model.UnpaidOrderHoldMinutes;
        _settings.CartHoldMinutes = model.CartHoldMinutes;
        _settings.EnableCartHoldTimer = model.EnableCartHoldTimer;
        _settings.ShowBookedTimeSlots = model.ShowBookedTimeSlots;
        _settings.EnableCustomerSelfReschedule = model.EnableCustomerSelfReschedule;
        _settings.RescheduleCutoffHours = model.RescheduleCutoffHours;
        _settings.EnableWaitlist = model.EnableWaitlist;
        _settings.MaxWaitlistEntriesPerSlot = model.MaxWaitlistEntriesPerSlot;
        _settings.WaitlistNotificationTimeoutMinutes = model.WaitlistNotificationTimeoutMinutes;
        _settings.AutoPromoteOnCancellation = model.AutoPromoteOnCancellation;
        _settings.QRCodeSecretKey = model.QRCodeSecretKey;
        _settings.AllowedScannerRoles = model.AllowedScannerRoles;

        await _settingService.SaveSettingAsync(_settings);
        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.Configuration.Saved"));

        return RedirectToAction(nameof(Configure));
    }

    #endregion

    #region Resources

    public async Task<IActionResult> Resources()
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var model = new ResourceSearchModel();
        model.SetGridPageSize();
        model.AvailableResourceTypes = new List<SelectListItem>
        {
            new() { Text = await _localizationService.GetResourceAsync("Admin.Common.All"), Value = "0" }
        };
        foreach (var item in EnumOptions<ResourceType>())
            model.AvailableResourceTypes.Add(item);
        model.AvailableActiveOptions = new List<SelectListItem>
        {
            new() { Text = await _localizationService.GetResourceAsync("Admin.Common.All"), Value = "0" },
            new() { Text = "Active", Value = "1" },
            new() { Text = "Inactive", Value = "2" }
        };

        return View(ViewRoot + "Resources.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> ResourceList(ResourceSearchModel searchModel)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var resources = await _bookingService.GetAllResourcesAsync();
        if (!string.IsNullOrWhiteSpace(searchModel.SearchName))
            resources = resources.Where(r => r.Name?.Contains(searchModel.SearchName, StringComparison.InvariantCultureIgnoreCase) == true).ToList();
        if (searchModel.SearchResourceTypeId > 0)
            resources = resources.Where(r => r.ResourceTypeId == searchModel.SearchResourceTypeId).ToList();
        if (searchModel.SearchActiveId == 1)
            resources = resources.Where(r => r.Active).ToList();
        else if (searchModel.SearchActiveId == 2)
            resources = resources.Where(r => !r.Active).ToList();

        var paged = resources.ToPagedList(searchModel);
        var model = new ResourceListModel().PrepareToGrid(searchModel, paged, () => paged.Select(r => new ResourceModel
        {
            Id = r.Id,
            Name = r.Name,
            ResourceTypeId = r.ResourceTypeId,
            ResourceTypeName = r.ResourceType.ToString(),
            Capacity = r.Capacity,
            ExternalICalUrl = r.ExternalICalUrl,
            Sku = r.Sku,
            Location = r.Location,
            Active = r.Active
        }));

        return Json(model);
    }

    public async Task<IActionResult> ResourceCreate()
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var model = new ResourceModel
        {
            Active = true,
            Capacity = 1,
            AvailableResourceTypes = EnumOptions<ResourceType>(),
            WeeklyHours = DefaultWeeklyHours()
        };
        return View(ViewRoot + "ResourceCreate.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> ResourceCreate(ResourceModel model)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        if (ModelState.IsValid)
        {
            var resource = new BookingResource
            {
                Name = model.Name,
                ResourceTypeId = model.ResourceTypeId,
                Capacity = model.Capacity,
                ExternalICalUrl = model.ExternalICalUrl,
                Sku = model.Sku,
                Location = model.Location,
                Active = model.Active
            };
            await _bookingService.InsertResourceAsync(resource);
            await SaveWeeklyHoursAsync(resource.Id, model.WeeklyHours);
            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.Resources.Added"));
            return RedirectToAction(nameof(Resources));
        }

        model.AvailableResourceTypes = EnumOptions<ResourceType>(model.ResourceTypeId);
        model.WeeklyHours ??= DefaultWeeklyHours();
        return View(ViewRoot + "ResourceCreate.cshtml", model);
    }

    public async Task<IActionResult> ResourceEdit(int id)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var resource = await _bookingService.GetResourceByIdAsync(id);
        if (resource == null)
            return RedirectToAction(nameof(Resources));

        var model = new ResourceModel
        {
            Id = resource.Id,
            Name = resource.Name,
            ResourceTypeId = resource.ResourceTypeId,
            Capacity = resource.Capacity,
            ExternalICalUrl = resource.ExternalICalUrl,
            Sku = resource.Sku,
            Location = resource.Location,
            Active = resource.Active,
            AvailableResourceTypes = EnumOptions<ResourceType>(resource.ResourceTypeId),
            WeeklyHours = await LoadWeeklyHoursAsync(resource.Id)
        };
        return View(ViewRoot + "ResourceEdit.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> ResourceEdit(ResourceModel model)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var resource = await _bookingService.GetResourceByIdAsync(model.Id);
        if (resource == null)
            return RedirectToAction(nameof(Resources));

        if (ModelState.IsValid)
        {
            resource.Name = model.Name;
            resource.ResourceTypeId = model.ResourceTypeId;
            resource.Capacity = model.Capacity;
            resource.ExternalICalUrl = model.ExternalICalUrl;
            resource.Sku = model.Sku;
            resource.Location = model.Location;
            resource.Active = model.Active;
            await _bookingService.UpdateResourceAsync(resource);
            await SaveWeeklyHoursAsync(resource.Id, model.WeeklyHours);
            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.Resources.Updated"));
            return RedirectToAction(nameof(Resources));
        }

        model.AvailableResourceTypes = EnumOptions<ResourceType>(model.ResourceTypeId);
        model.WeeklyHours ??= await LoadWeeklyHoursAsync(resource.Id);
        return View(ViewRoot + "ResourceEdit.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> ResourceDelete(int id)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var resource = await _bookingService.GetResourceByIdAsync(id);
        if (resource != null)
            await _bookingService.DeleteResourceAsync(resource);

        return new NullJsonResult();
    }

    #endregion

    #region Price Rules

    public async Task<IActionResult> PriceRules()
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var model = new PriceRuleSearchModel();
        model.SetGridPageSize();
        model.AvailableConfigs = await PrepareConfigOptionsAsync();
        model.AvailableActiveOptions = new List<SelectListItem>
        {
            new() { Text = await _localizationService.GetResourceAsync("Admin.Common.All"), Value = "0" },
            new() { Text = "Active", Value = "1" },
            new() { Text = "Inactive", Value = "2" }
        };
        return View(ViewRoot + "PriceRules.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> PriceRuleList(PriceRuleSearchModel searchModel)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var rules = await _bookingService.GetAllPriceRulesAsync(searchModel.SearchConfigId > 0 ? searchModel.SearchConfigId : null);
        if (!string.IsNullOrWhiteSpace(searchModel.SearchName))
            rules = rules.Where(r => r.Name?.Contains(searchModel.SearchName, StringComparison.InvariantCultureIgnoreCase) == true).ToList();
        if (searchModel.SearchActiveId == 1)
            rules = rules.Where(r => r.Active).ToList();
        else if (searchModel.SearchActiveId == 2)
            rules = rules.Where(r => !r.Active).ToList();

        var paged = rules.ToPagedList(searchModel);
        var model = new PriceRuleListModel().PrepareToGrid(searchModel, paged, () => paged.Select(r => new PriceRuleModel
        {
            Id = r.Id,
            BookingProductConfigId = r.BookingProductConfigId,
            Name = r.Name,
            RuleTypeId = r.RuleTypeId,
            RuleTypeName = r.RuleType.ToString(),
            Value = r.Value,
            MinDuration = r.MinDuration,
            DisplayOrder = r.DisplayOrder,
            Active = r.Active
        }));
        return Json(model);
    }

    public async Task<IActionResult> PriceRuleCreate()
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var model = new PriceRuleModel
        {
            Active = true,
            AvailableConfigs = await PrepareConfigOptionsAsync(withAll: false),
            AvailableRuleTypes = EnumOptions<PriceRuleType>()
        };
        return View(ViewRoot + "PriceRuleCreate.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> PriceRuleCreate(PriceRuleModel model)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        if (ModelState.IsValid)
        {
            await _bookingService.InsertPriceRuleAsync(new BookingPriceRule
            {
                BookingProductConfigId = model.BookingProductConfigId,
                Name = model.Name,
                RuleTypeId = model.RuleTypeId,
                Value = model.Value,
                MinDuration = model.MinDuration,
                DayOfWeek = model.DayOfWeek,
                DisplayOrder = model.DisplayOrder,
                Active = model.Active
            });
            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.PriceRules.Added"));
            return RedirectToAction(nameof(PriceRules));
        }

        model.AvailableConfigs = await PrepareConfigOptionsAsync(model.BookingProductConfigId, false);
        model.AvailableRuleTypes = EnumOptions<PriceRuleType>(model.RuleTypeId);
        return View(ViewRoot + "PriceRuleCreate.cshtml", model);
    }

    public async Task<IActionResult> PriceRuleEdit(int id)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var rule = await _bookingService.GetPriceRuleByIdAsync(id);
        if (rule == null)
            return RedirectToAction(nameof(PriceRules));

        var model = new PriceRuleModel
        {
            Id = rule.Id,
            BookingProductConfigId = rule.BookingProductConfigId,
            Name = rule.Name,
            RuleTypeId = rule.RuleTypeId,
            Value = rule.Value,
            MinDuration = rule.MinDuration,
            DayOfWeek = rule.DayOfWeek,
            DisplayOrder = rule.DisplayOrder,
            Active = rule.Active,
            AvailableConfigs = await PrepareConfigOptionsAsync(rule.BookingProductConfigId, false),
            AvailableRuleTypes = EnumOptions<PriceRuleType>(rule.RuleTypeId)
        };
        return View(ViewRoot + "PriceRuleEdit.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> PriceRuleEdit(PriceRuleModel model)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var rule = await _bookingService.GetPriceRuleByIdAsync(model.Id);
        if (rule == null)
            return RedirectToAction(nameof(PriceRules));

        if (ModelState.IsValid)
        {
            rule.BookingProductConfigId = model.BookingProductConfigId;
            rule.Name = model.Name;
            rule.RuleTypeId = model.RuleTypeId;
            rule.Value = model.Value;
            rule.MinDuration = model.MinDuration;
            rule.DayOfWeek = model.DayOfWeek;
            rule.DisplayOrder = model.DisplayOrder;
            rule.Active = model.Active;
            await _bookingService.UpdatePriceRuleAsync(rule);
            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.PriceRules.Updated"));
            return RedirectToAction(nameof(PriceRules));
        }

        model.AvailableConfigs = await PrepareConfigOptionsAsync(model.BookingProductConfigId, false);
        model.AvailableRuleTypes = EnumOptions<PriceRuleType>(model.RuleTypeId);
        return View(ViewRoot + "PriceRuleEdit.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> PriceRuleDelete(int id)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var rule = await _bookingService.GetPriceRuleByIdAsync(id);
        if (rule != null)
            await _bookingService.DeletePriceRuleAsync(rule);

        return new NullJsonResult();
    }

    #endregion

    #region Addon Extras

    public async Task<IActionResult> AddonExtras()
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var model = new AddonExtraSearchModel();
        model.SetGridPageSize();
        model.AvailableConfigs = await PrepareConfigOptionsAsync();
        return View(ViewRoot + "AddonExtras.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> AddonExtraList(AddonExtraSearchModel searchModel)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var addons = await _bookingService.GetAllAddonExtrasAsync(searchModel.SearchConfigId > 0 ? searchModel.SearchConfigId : null);
        if (!string.IsNullOrWhiteSpace(searchModel.SearchName))
            addons = addons.Where(a => a.Name?.Contains(searchModel.SearchName, StringComparison.InvariantCultureIgnoreCase) == true).ToList();

        var paged = addons.ToPagedList(searchModel);
        var model = new AddonExtraListModel().PrepareToGrid(searchModel, paged, () => paged.Select(a => new AddonExtraModel
        {
            Id = a.Id,
            BookingProductConfigId = a.BookingProductConfigId,
            Name = a.Name,
            Price = a.Price,
            BillingTypeId = a.BillingTypeId,
            BillingTypeName = a.BillingType.ToString(),
            IsRequired = a.IsRequired,
            DisplayOrder = a.DisplayOrder
        }));
        return Json(model);
    }

    public async Task<IActionResult> AddonExtraCreate()
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var model = new AddonExtraModel
        {
            AvailableConfigs = await PrepareConfigOptionsAsync(withAll: false),
            AvailableBillingTypes = EnumOptions<AddonBillingType>()
        };
        return View(ViewRoot + "AddonExtraCreate.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> AddonExtraCreate(AddonExtraModel model)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        if (ModelState.IsValid)
        {
            await _bookingService.InsertAddonExtraAsync(new BookingAddonExtra
            {
                BookingProductConfigId = model.BookingProductConfigId,
                Name = model.Name,
                Price = model.Price,
                BillingTypeId = model.BillingTypeId,
                IsRequired = model.IsRequired,
                DisplayOrder = model.DisplayOrder
            });
            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.AddonExtras.Added"));
            return RedirectToAction(nameof(AddonExtras));
        }

        model.AvailableConfigs = await PrepareConfigOptionsAsync(model.BookingProductConfigId, false);
        model.AvailableBillingTypes = EnumOptions<AddonBillingType>(model.BillingTypeId);
        return View(ViewRoot + "AddonExtraCreate.cshtml", model);
    }

    public async Task<IActionResult> AddonExtraEdit(int id)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var addon = await _bookingService.GetAddonExtraByIdAsync(id);
        if (addon == null)
            return RedirectToAction(nameof(AddonExtras));

        var model = new AddonExtraModel
        {
            Id = addon.Id,
            BookingProductConfigId = addon.BookingProductConfigId,
            Name = addon.Name,
            Price = addon.Price,
            BillingTypeId = addon.BillingTypeId,
            IsRequired = addon.IsRequired,
            DisplayOrder = addon.DisplayOrder,
            AvailableConfigs = await PrepareConfigOptionsAsync(addon.BookingProductConfigId, false),
            AvailableBillingTypes = EnumOptions<AddonBillingType>(addon.BillingTypeId)
        };
        return View(ViewRoot + "AddonExtraEdit.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> AddonExtraEdit(AddonExtraModel model)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var addon = await _bookingService.GetAddonExtraByIdAsync(model.Id);
        if (addon == null)
            return RedirectToAction(nameof(AddonExtras));

        if (ModelState.IsValid)
        {
            addon.BookingProductConfigId = model.BookingProductConfigId;
            addon.Name = model.Name;
            addon.Price = model.Price;
            addon.BillingTypeId = model.BillingTypeId;
            addon.IsRequired = model.IsRequired;
            addon.DisplayOrder = model.DisplayOrder;
            await _bookingService.UpdateAddonExtraAsync(addon);
            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.AddonExtras.Updated"));
            return RedirectToAction(nameof(AddonExtras));
        }

        model.AvailableConfigs = await PrepareConfigOptionsAsync(model.BookingProductConfigId, false);
        model.AvailableBillingTypes = EnumOptions<AddonBillingType>(model.BillingTypeId);
        return View(ViewRoot + "AddonExtraEdit.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> AddonExtraDelete(int id)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var addon = await _bookingService.GetAddonExtraByIdAsync(id);
        if (addon != null)
            await _bookingService.DeleteAddonExtraAsync(addon);

        return new NullJsonResult();
    }

    #endregion

    #region Waitlist

    public async Task<IActionResult> Waitlist()
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var model = new WaitlistSearchModel();
        model.SetGridPageSize();
        model.AvailableConfigs = await PrepareConfigOptionsAsync();
        model.AvailableStatuses = new List<SelectListItem>
        {
            new() { Text = await _localizationService.GetResourceAsync("Admin.Common.All"), Value = "0" }
        };
        foreach (var item in EnumOptions<WaitlistEntryStatus>())
            model.AvailableStatuses.Add(item);

        return View(ViewRoot + "Waitlist.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> WaitlistList(WaitlistSearchModel searchModel)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        WaitlistEntryStatus? status = searchModel.SearchStatusId > 0 ? (WaitlistEntryStatus)searchModel.SearchStatusId : null;
        var entries = await _waitlistService.GetAllWaitlistEntriesAsync(
            searchModel.SearchConfigId > 0 ? searchModel.SearchConfigId : null,
            status);

        if (searchModel.SearchCustomerId > 0)
            entries = entries.Where(e => e.CustomerId == searchModel.SearchCustomerId).ToList();

        var paged = entries.ToPagedList(searchModel);
        var model = new WaitlistListModel().PrepareToGrid(searchModel, paged, () => paged.Select(w => new WaitlistModel
        {
            Id = w.Id,
            BookingProductConfigId = w.BookingProductConfigId,
            CustomerId = w.CustomerId,
            RequestedStartDateTimeUtc = w.RequestedStartDateTimeUtc,
            RequestedStartDateTimeText = w.RequestedStartDateTimeUtc.ToString("g") + " UTC",
            StatusId = w.StatusId,
            StatusName = w.Status.ToString(),
            OfferExpiresAtUtc = w.OfferExpiresAtUtc,
            OfferExpiresAtText = w.OfferExpiresAtUtc?.ToString("g") ?? "-",
            UniqueReservationToken = w.UniqueReservationToken,
            CreatedOnUtc = w.CreatedOnUtc
        }));
        return Json(model);
    }

    [HttpPost]
    public async Task<IActionResult> WaitlistDelete(int id)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var entry = await _waitlistService.GetWaitlistEntryByIdAsync(id);
        if (entry != null)
            await _waitlistService.DeleteWaitlistEntryAsync(entry);

        return new NullJsonResult();
    }

    #endregion

    #region QR Scanner

    public async Task<IActionResult> Scan()
    {
        if (!await _permissionService.AuthorizeAsync(BookingSystemPermissionProvider.USE_QR_SCANNER) &&
            !await CanManageAsync())
            return AccessDeniedView();

        return View(ViewRoot + "Scan.cshtml", new ScanModel());
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public IActionResult ValidateScan([FromBody] ScanValidateRequest request)
    {
        var payload = request?.ScannedPayload;
        if (string.IsNullOrWhiteSpace(payload))
            return Json(new { success = false, message = "Empty scanner payload." });

        var result = _qrScanService.ValidateScannedToken(payload);
        if (!result.IsValid)
            return Json(new { success = false, message = result.Message });

        return Json(new
        {
            success = true,
            message = result.Message,
            passId = result.Pass.Id,
            passGuid = result.Pass.PassGuid,
            passStatus = result.Pass.PassStatus.ToString(),
            orderItemId = result.Pass.BookingOrderItemDetailsId
        });
    }

    #endregion

    #region Bookings

    public async Task<IActionResult> Bookings()
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var model = new BookingSearchModel();
        model.SetGridPageSize();
        model.AvailableStatuses = new List<SelectListItem>
        {
            new() { Text = await _localizationService.GetResourceAsync("Admin.Common.All"), Value = "0" }
        };
        foreach (var item in EnumOptions<BookingStatus>())
            model.AvailableStatuses.Add(item);
        model.AvailableBookingTypes = new List<SelectListItem>
        {
            new() { Text = await _localizationService.GetResourceAsync("Admin.Common.All"), Value = "0" }
        };
        foreach (var item in EnumOptions<BookingType>())
            model.AvailableBookingTypes.Add(item);

        return View(ViewRoot + "Bookings.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> BookingList(BookingSearchModel searchModel)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var rows = await BuildAdminBookingRowsAsync(searchModel);
        var paged = rows.ToPagedList(searchModel);
        var model = new BookingListModel().PrepareToGrid(searchModel, paged, () => paged);
        return Json(model);
    }

    public async Task<IActionResult> BookingsExport(string searchProductName, int searchStatusId, int searchBookingTypeId)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var rows = await BuildAdminBookingRowsAsync(new BookingSearchModel
        {
            SearchProductName = searchProductName,
            SearchStatusId = searchStatusId,
            SearchBookingTypeId = searchBookingTypeId
        });

        var sb = new StringBuilder();
        sb.AppendLine("Id,OrderId,Product,Customer,Type,Start,End,Status");
        foreach (var row in rows)
        {
            sb.AppendLine(string.Join(",",
                row.Id,
                row.OrderId,
                Csv(row.ProductName),
                Csv(row.CustomerEmail),
                Csv(row.BookingTypeName),
                Csv(row.StartDate),
                Csv(row.EndDate),
                Csv(row.Status)));
        }

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"bookings-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    [HttpPost]
    public async Task<IActionResult> BookingCancel(int id)
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var booking = await _bookingService.GetBookingOrderItemDetailsByIdAsync(id);
        if (booking == null)
            return Json(new { success = false });

        booking.BookingStatus = BookingStatus.Cancelled;
        await _bookingService.UpdateBookingOrderItemDetailsAsync(booking);
        await _waitlistService.ProcessAutoPromotionOnCancellationAsync(booking.BookingProductConfigId, booking.StartDateTimeUtc);
        return new NullJsonResult();
    }

    private async Task<IList<AdminBookingModel>> BuildAdminBookingRowsAsync(BookingSearchModel searchModel)
    {
        var bookings = await _bookingService.GetAllBookingOrderItemsAsync(
            status: searchModel.SearchStatusId > 0 ? (BookingStatus?)searchModel.SearchStatusId : null);

        var rows = new List<AdminBookingModel>();
        foreach (var booking in bookings)
        {
            var config = await _bookingService.GetBookingProductConfigByIdAsync(booking.BookingProductConfigId);
            if (searchModel.SearchBookingTypeId > 0 && config?.BookingTypeId != searchModel.SearchBookingTypeId)
                continue;

            var orderItem = await _orderService.GetOrderItemByIdAsync(booking.OrderItemId);
            var order = orderItem != null ? await _orderService.GetOrderByIdAsync(orderItem.OrderId) : null;
            var product = orderItem != null ? await _productService.GetProductByIdAsync(orderItem.ProductId) : null;
            var customer = order != null ? await _customerService.GetCustomerByIdAsync(order.CustomerId) : null;

            if (!string.IsNullOrWhiteSpace(searchModel.SearchProductName) &&
                product?.Name?.Contains(searchModel.SearchProductName, StringComparison.InvariantCultureIgnoreCase) != true)
                continue;

            rows.Add(new AdminBookingModel
            {
                Id = booking.Id,
                OrderId = order?.Id ?? 0,
                OrderItemId = booking.OrderItemId,
                ProductName = product?.Name ?? $"#{booking.OrderItemId}",
                CustomerEmail = customer?.Email ?? "",
                BookingTypeName = config?.BookingType.ToString() ?? "",
                StartDate = booking.StartDateTimeUtc.ToString("g"),
                EndDate = booking.EndDateTimeUtc.ToString("g"),
                Status = booking.BookingStatus.ToString(),
                BookingStatusId = booking.BookingStatusId
            });
        }

        return rows;
    }

    private static string Csv(string value)
    {
        value ??= "";
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }

    #endregion

    #region Calendar

    public async Task<IActionResult> Calendar()
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var bookings = await _bookingService.GetAllBookingOrderItemsAsync();
        var events = new List<CalendarEventItemModel>();
        foreach (var booking in bookings.Where(b => b.BookingStatus != BookingStatus.Cancelled))
        {
            var config = await _bookingService.GetBookingProductConfigByIdAsync(booking.BookingProductConfigId);
            var orderItem = await _orderService.GetOrderItemByIdAsync(booking.OrderItemId);
            var product = orderItem != null ? await _productService.GetProductByIdAsync(orderItem.ProductId) : null;
            var order = orderItem != null ? await _orderService.GetOrderByIdAsync(orderItem.OrderId) : null;
            var customer = order != null ? await _customerService.GetCustomerByIdAsync(order.CustomerId) : null;
            var resource = booking.ResourceId.HasValue
                ? await _bookingService.GetResourceByIdAsync(booking.ResourceId.Value)
                : null;
            var type = config?.BookingType ?? BookingType.Rental;
            var productName = product?.Name ?? "Booking";
            events.Add(new CalendarEventItemModel
            {
                Id = booking.Id,
                Title = productName,
                ProductName = productName,
                Start = booking.StartDateTimeUtc.ToString("s"),
                End = booking.EndDateTimeUtc.ToString("s"),
                ResourceId = booking.ResourceId,
                ResourceName = resource?.Name,
                Status = booking.BookingStatus.ToString(),
                Color = CalendarColor(booking.BookingStatus, type),
                Url = orderItem != null ? $"/Admin/Order/Edit/{orderItem.OrderId}" : null,
                BookingTypeId = (int)type,
                BookingTypeName = type.ToString(),
                CustomerEmail = customer?.Email,
                UsesTimeSlots = config?.SlotLengthMinutes > 0
            });
        }

        return View(ViewRoot + "Calendar.cshtml", new CalendarMatrixModel { Events = events });
    }

    #endregion
}
