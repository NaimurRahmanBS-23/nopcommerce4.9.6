using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Services.Localization;
using Nop.Services.Stores;
using Nop.Web.Areas.Admin.Factories;
using Nop.Web.Areas.Admin.Infrastructure.Mapper.Extensions;
using Nop.Web.Framework.Factories;
using Nop.Web.Framework.Models.Extensions;
using NopStation.Plugin.Misc.Core.Areas.Admin.Models.SMS;
using NopStation.Plugin.Misc.Core.Domains.SMS;
using NopStation.Plugin.Misc.Core.Services.SMS;

namespace NopStation.Plugin.Misc.Core.Areas.Admin.Factories;

public class SmsTemplateModelFactory : ISmsTemplateModelFactory
{
    #region Fields

    private readonly ILocalizationService _localizationService;
    private readonly ISmsTemplateService _smsTemplateService;
    private readonly ILocalizedModelFactory _localizedModelFactory;
    private readonly ISmsTokenProvider _smsTokenProvider;
    private readonly IStoreMappingSupportedModelFactory _storeMappingSupportedModelFactory;
    private readonly IAclSupportedModelFactory _aclSupportedModelFactory;
    private readonly ISmsPluginManager _smsPluginManager;
    private readonly IStoreService _storeService;

    #endregion

    #region Ctor

    public SmsTemplateModelFactory(ILocalizationService localizationService,
        ISmsTemplateService smsTemplateService,
        ILocalizedModelFactory localizedModelFactory,
        ISmsTokenProvider smsTokenProvider,
        IStoreMappingSupportedModelFactory storeMappingSupportedModelFactory,
        IAclSupportedModelFactory aclSupportedModelFactory,
        ISmsPluginManager smsPluginManager,
        IStoreService storeService)
    {
        _localizationService = localizationService;
        _smsTemplateService = smsTemplateService;
        _localizedModelFactory = localizedModelFactory;
        _smsTokenProvider = smsTokenProvider;
        _storeMappingSupportedModelFactory = storeMappingSupportedModelFactory;
        _aclSupportedModelFactory = aclSupportedModelFactory;
        _smsPluginManager = smsPluginManager;
        _storeService = storeService;
    }

    #endregion

    #region Methods

    public virtual SmsTemplateSearchModel PrepareSmsTemplateSearchModel(SmsTemplateSearchModel searchModel)
    {
        ArgumentNullException.ThrowIfNull(searchModel);

        searchModel.SetGridPageSize();

        return searchModel;
    }

    public virtual async Task<SmsTemplateListModel> PrepareSmsTemplateListModelAsync(SmsTemplateSearchModel searchModel)
    {
        ArgumentNullException.ThrowIfNull(searchModel);

        var isActive = searchModel.SearchActiveId == 0 ? null : (bool?)(searchModel.SearchActiveId == 1);

        var smsTemplates = (await _smsTemplateService.GetAllSmsTemplatesAsync(0, searchModel.SearchKeywords, isActive)).ToPagedList(searchModel);

        //prepare store names (to avoid loading for each message template)
        var stores = (await _storeService.GetAllStoresAsync()).Select(store => new { store.Id, store.Name }).ToList();


        var model = await new SmsTemplateListModel().PrepareToGridAsync(searchModel, smsTemplates, () =>
        {
            return smsTemplates.SelectAwait(async smsTemplate =>
            {
                //fill in model values from the entity
                var smsTemplateModel = smsTemplate.ToModel<SmsTemplateModel>();

                //fill in additional values (not existing in the entity)
                if (smsTemplate.LimitedToStores)
                {
                    await _storeMappingSupportedModelFactory.PrepareModelStoresAsync(smsTemplateModel, smsTemplate, false);
                    var storeNames = stores
                        .Where(store => smsTemplateModel.SelectedStoreIds.Contains(store.Id)).Select(store => store.Name);
                    smsTemplateModel.ListOfStores = string.Join(", ", storeNames);
                }
                else
                {
                    var allstores = await _localizationService.GetResourceAsync("Admin.Configuration.Settings.AllSettings.Fields.StoreName.AllStores");
                    smsTemplateModel.ListOfStores = allstores;
                }

                return smsTemplateModel;
            });
        });

        return model;
    }

    public virtual async Task<SmsTemplateModel> PrepareSmsTemplateModelAsync(SmsTemplateModel model,
        SmsTemplate smsTemplate, bool excludeProperties = false)
    {
        Func<SmsTemplateLocalizedModel, int, Task> localizedModelConfiguration = null;

        if (smsTemplate != null)
        {
            model = model ?? smsTemplate.ToModel<SmsTemplateModel>();
            model.Name = smsTemplate.Name;
        }

        if (!excludeProperties)
        {
            var tokenGroups = smsTemplate == null
                ? Array.Empty<string>()
                : _smsTokenProvider.GetTokenGroups(smsTemplate);
            var allowedTokens = string.Join(", ", _smsTokenProvider.GetListOfAllowedTokens(tokenGroups));
            model.AllowedTokens = $"{allowedTokens}{Environment.NewLine}{Environment.NewLine}" +
                $"{await _localizationService.GetResourceAsync("Admin.ContentManagement.MessageTemplates.Tokens.ConditionalStatement")}{Environment.NewLine}";

            model.Locales = await _localizedModelFactory.PrepareLocalizedModelsAsync(localizedModelConfiguration);

            //prepare available SMS providers
            var smsPlugins = await _smsPluginManager.LoadSmsPluginsAsync();
            model.AvailableSmsProviders.Add(new SelectListItem
            {
                Text = await _localizationService.GetResourceAsync("Admin.Common.Select"),
                Value = string.Empty
            });
            foreach (var plugin in smsPlugins)
            {
                model.AvailableSmsProviders.Add(new SelectListItem
                {
                    Text = plugin.PluginDescriptor.FriendlyName,
                    Value = plugin.PluginDescriptor.SystemName,
                    Selected = plugin.PluginDescriptor.SystemName == model.ProviderSystemName
                });
            }
        }

        await _aclSupportedModelFactory.PrepareModelCustomerRolesAsync(model, nameof(SmsTemplate));

        await _storeMappingSupportedModelFactory.PrepareModelStoresAsync(model, smsTemplate, excludeProperties);

        return model;
    }

    #endregion
}
