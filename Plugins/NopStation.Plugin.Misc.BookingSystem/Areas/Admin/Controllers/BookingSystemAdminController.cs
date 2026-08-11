using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Messages;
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

    private async Task<IList<SelectListItem>> PrepareProductOptionsAsync(int selectedId = 0)
    {
        var products = await _productService.SearchProductsAsync(
            showHidden: true,
            pageSize: 500);

        var items = new List<SelectListItem>
        {
            new() { Text = await _localizationService.GetResourceAsync("Admin.Common.Select"), Value = "0" }
        };
        items.AddRange(products
            .Where(p => !p.Deleted)
            .OrderBy(p => p.Name)
            .Select(p => new SelectListItem
            {
                Text = $"{p.Name} (Id: {p.Id})",
                Value = p.Id.ToString(),
                Selected = p.Id == selectedId
            }));
        return items;
    }

    private async Task<IList<SelectListItem>> PrepareResourceOptionsAsync(IList<int> selectedIds = null)
    {
        selectedIds ??= new List<int>();
        var resources = await _bookingService.GetAllResourcesAsync();
        return resources
            .Where(r => r.Active)
            .OrderBy(r => r.Name)
            .Select(r => new SelectListItem
            {
                Text = $"{r.Name} ({r.ResourceType})",
                Value = r.Id.ToString(),
                Selected = selectedIds.Contains(r.Id)
            }).ToList();
    }

    private async Task PrepareProductConfigModelAsync(ProductConfigModel model)
    {
        model.AvailableProducts = await PrepareProductOptionsAsync(model.ProductId);
        model.AvailableBookingTypes = EnumOptions<BookingType>(model.BookingTypeId);
        model.AvailableResources = await PrepareResourceOptionsAsync(model.SelectedResourceIds);
    }

    private async Task SyncResourceMappingsAsync(int configId, IList<int> selectedResourceIds)
    {
        selectedResourceIds ??= new List<int>();
        var existing = await _bookingService.GetResourceMappingsByConfigIdAsync(configId);
        foreach (var mapping in existing.Where(m => !selectedResourceIds.Contains(m.ResourceId)).ToList())
            await _bookingService.DeleteResourceMappingAsync(mapping);

        var existingIds = existing.Select(m => m.ResourceId).ToHashSet();
        foreach (var resourceId in selectedResourceIds.Where(id => id > 0 && !existingIds.Contains(id)))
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

        // Book Now replaces the default Add to cart / Rent button (quantity lives in our flow)
        if (!product.DisableBuyButton)
        {
            product.DisableBuyButton = true;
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
                Enabled = model.Enabled
            };
            await _bookingService.InsertBookingProductConfigAsync(config);
            await SyncResourceMappingsAsync(config.Id, model.SelectedResourceIds);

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
            Enabled = config.Enabled,
            PrepareProductForCheckout = true,
            SelectedResourceIds = mappings.Select(m => m.ResourceId).ToList()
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
            config.Enabled = model.Enabled;
            await _bookingService.UpdateBookingProductConfigAsync(config);
            await SyncResourceMappingsAsync(config.Id, model.SelectedResourceIds);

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
            EnableCustomerSelfReschedule = _settings.EnableCustomerSelfReschedule,
            RescheduleCutoffHours = _settings.RescheduleCutoffHours,
            EnableWaitlist = _settings.EnableWaitlist,
            MaxWaitlistEntriesPerSlot = _settings.MaxWaitlistEntriesPerSlot,
            WaitlistNotificationTimeoutMinutes = _settings.WaitlistNotificationTimeoutMinutes,
            AutoPromoteOnCancellation = _settings.AutoPromoteOnCancellation,
            QRCodeSecretKey = _settings.QRCodeSecretKey,
            AllowedScannerRoles = _settings.AllowedScannerRoles
        };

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

        var model = new ResourceModel { Active = true, Capacity = 1, AvailableResourceTypes = EnumOptions<ResourceType>() };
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
            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.Resources.Added"));
            return RedirectToAction(nameof(Resources));
        }

        model.AvailableResourceTypes = EnumOptions<ResourceType>(model.ResourceTypeId);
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
            AvailableResourceTypes = EnumOptions<ResourceType>(resource.ResourceTypeId)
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
            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("NopStation.Plugins.BookingSystem.Admin.Resources.Updated"));
            return RedirectToAction(nameof(Resources));
        }

        model.AvailableResourceTypes = EnumOptions<ResourceType>(model.ResourceTypeId);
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

    #region Calendar

    public async Task<IActionResult> Calendar()
    {
        if (!await CanManageAsync())
            return AccessDeniedView();

        var bookings = await _bookingService.GetAllBookingOrderItemsAsync();
        var model = new CalendarMatrixModel
        {
            Events = bookings.Select(b => new CalendarEventItemModel
            {
                Id = b.Id,
                Title = $"Booking #{b.OrderItemId}",
                Start = b.StartDateTimeUtc.ToString("s"),
                End = b.EndDateTimeUtc.ToString("s"),
                ResourceId = b.ResourceId,
                Status = b.BookingStatus.ToString(),
                Color = b.BookingStatus == BookingStatus.Confirmed ? "#28a745" : "#ffc107"
            }).ToList()
        };

        return View(ViewRoot + "Calendar.cshtml", model);
    }

    #endregion
}
