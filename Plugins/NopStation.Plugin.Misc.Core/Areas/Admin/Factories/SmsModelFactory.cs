using Nop.Services.Plugins;
using Nop.Web.Areas.Admin.Infrastructure.Mapper.Extensions;
using Nop.Web.Framework.Models.Extensions;
using NopStation.Plugin.Misc.Core.Areas.Admin.Models.SMS;
using NopStation.Plugin.Misc.Core.Services.SMS;

namespace NopStation.Plugin.Misc.Core.Areas.Admin.Factories;

public class SmsModelFactory : ISmsModelFactory
{
    #region Fields

    private readonly ISmsPluginManager _smsPluginManager;
    private readonly IPluginService _pluginService;

    #endregion

    #region Ctor

    public SmsModelFactory(ISmsPluginManager smsPluginManager,
        IPluginService pluginService)
    {
        _smsPluginManager = smsPluginManager;
        _pluginService = pluginService;
    }

    #endregion

    #region Methods

    public virtual Task<SmsProviderSearchModel> PrepareSmsProviderSearchModelAsync(SmsProviderSearchModel searchModel)
    {
        ArgumentNullException.ThrowIfNull(searchModel);

        searchModel.SetGridPageSize();

        return Task.FromResult(searchModel);
    }

    public virtual async Task<SmsProviderListModel> PrepareSmsProviderListModelAsync(SmsProviderSearchModel searchModel)
    {
        ArgumentNullException.ThrowIfNull(searchModel);

        var smsPlugins = (await _smsPluginManager.LoadSmsPluginsAsync()).ToList().ToPagedList(searchModel);

        var model = await new SmsProviderListModel().PrepareToGridAsync(searchModel, smsPlugins, () =>
        {
            return smsPlugins.SelectAwait(async plugin =>
            {
                var providerModel = plugin.ToPluginModel<SmsProviderModel>();
                providerModel.IsActive = await plugin.IsActiveAsync();
                providerModel.ConfigurationUrl = plugin.GetConfigurationPageUrl();
                providerModel.LogoUrl = await _pluginService.GetPluginLogoUrlAsync(plugin.PluginDescriptor);

                return providerModel;
            });
        });

        return model;
    }

    #endregion
}
