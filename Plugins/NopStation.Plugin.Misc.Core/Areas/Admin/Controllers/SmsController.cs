using Microsoft.AspNetCore.Mvc;
using Nop.Core.Events;
using Nop.Services.Plugins;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Mvc.Filters;
using NopStation.Plugin.Misc.Core.Areas.Admin.Factories;
using NopStation.Plugin.Misc.Core.Areas.Admin.Models.SMS;
using NopStation.Plugin.Misc.Core.Controllers;
using NopStation.Plugin.Misc.Core.Domains.SMS;
using NopStation.Plugin.Misc.Core.Filters;
using NopStation.Plugin.Misc.Core.Helpers;
using NopStation.Plugin.Misc.Core.Services.SMS;

namespace NopStation.Plugin.Misc.Core.Areas.Admin.Controllers;

public class SmsController : NopStationAdminController
{
    #region Fields

    private readonly ISmsModelFactory _smsModelFactory;
    private readonly ISmsPluginManager _smsPluginManager;
    private readonly IEventPublisher _eventPublisher;
    private readonly ISettingHelper<SmsSettings, SmsSettingsModel> _settingHelper;

    #endregion

    #region Ctor

    public SmsController(ISmsModelFactory smsModelFactory,
        ISmsPluginManager smsPluginManager,
        IEventPublisher eventPublisher,
        ISettingHelper<SmsSettings, SmsSettingsModel> settingHelper)
    {
        _smsModelFactory = smsModelFactory;
        _smsPluginManager = smsPluginManager;
        _eventPublisher = eventPublisher;
        _settingHelper = settingHelper;
    }

    #endregion

    #region Methods

    [CheckPermission(CorePermissionProvider.MANAGE_SMS_CONFIGURATION)]
    public async Task<IActionResult> Configure()
    {
        var model = await _settingHelper.PrepareConfigurationModelAsync();
        return View(model);
    }

    [EditAccess, HttpPost]
    [CheckPermission(CorePermissionProvider.MANAGE_SMS_CONFIGURATION)]
    public async Task<IActionResult> Configure(SmsSettingsModel model)
    {
        await _settingHelper.SaveConfigurationModelAsync(model);
        return RedirectToAction(nameof(Configure));
    }

    [CheckPermission(CorePermissionProvider.MANAGE_SMS_PROVIDERS)]
    public async Task<IActionResult> Providers()
    {
        var model = await _smsModelFactory.PrepareSmsProviderSearchModelAsync(new SmsProviderSearchModel());
        return View(model);
    }

    [HttpPost]
    [CheckPermission(CorePermissionProvider.MANAGE_SMS_PROVIDERS)]
    public async Task<IActionResult> Providers(SmsProviderSearchModel searchModel)
    {
        var model = await _smsModelFactory.PrepareSmsProviderListModelAsync(searchModel);
        return Json(model);
    }

    [HttpPost]
    [CheckPermission(CorePermissionProvider.MANAGE_SMS_PROVIDERS)]
    public async Task<IActionResult> ProviderUpdate(SmsProviderModel model)
    {
        var plugins = await _smsPluginManager.LoadSmsPluginsAsync(pluginSystemName: model.SystemName);
        var plugin = plugins.FirstOrDefault();
        if (plugin == null)
            return new NullJsonResult();

        var pluginDescriptor = plugin.PluginDescriptor;
        pluginDescriptor.DisplayOrder = model.DisplayOrder;

        pluginDescriptor.Save();

        await _eventPublisher.PublishAsync(new PluginUpdatedEvent(pluginDescriptor));

        return new NullJsonResult();
    }

    #endregion
}
