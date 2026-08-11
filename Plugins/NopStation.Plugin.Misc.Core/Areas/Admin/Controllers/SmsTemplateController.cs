using Microsoft.AspNetCore.Mvc;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Services.Stores;
using Nop.Web.Areas.Admin.Infrastructure.Mapper.Extensions;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;
using NopStation.Plugin.Misc.Core.Areas.Admin.Factories;
using NopStation.Plugin.Misc.Core.Areas.Admin.Models.SMS;
using NopStation.Plugin.Misc.Core.Controllers;
using NopStation.Plugin.Misc.Core.Domains.SMS;
using NopStation.Plugin.Misc.Core.Services.SMS;

namespace NopStation.Plugin.Misc.Core.Areas.Admin.Controllers;

public class SmsTemplateController : NopStationAdminController
{
    #region Fields

    private readonly ISmsTemplateService _smsTemplateService;
    private readonly ISmsTemplateModelFactory _smsTemplateModelFactory;
    private readonly ILocalizationService _localizationService;
    private readonly ILocalizedEntityService _localizedEntityService;
    private readonly INotificationService _notificationService;
    private readonly IStoreMappingService _storeMappingService;
    private readonly IStoreService _storeService;
    private readonly IAclService _aclService;
    private readonly ICustomerService _customerService;

    #endregion

    #region Ctor

    public SmsTemplateController(ISmsTemplateService smsTemplateService,
        ISmsTemplateModelFactory smsTemplateModelFactory,
        ILocalizationService localizationService,
        ILocalizedEntityService localizedEntityService,
        INotificationService notificationService,
        IStoreMappingService storeMappingService,
        IStoreService storeService,
        IAclService aclService,
        ICustomerService customerService)
    {
        _smsTemplateService = smsTemplateService;
        _smsTemplateModelFactory = smsTemplateModelFactory;
        _localizationService = localizationService;
        _localizedEntityService = localizedEntityService;
        _notificationService = notificationService;
        _storeMappingService = storeMappingService;
        _storeService = storeService;
        _aclService = aclService;
        _customerService = customerService;
    }

    #endregion

    #region Utilities

    protected virtual async Task UpdateLocalesAsync(SmsTemplate smsTemplate, SmsTemplateModel model)
    {
        foreach (var localized in model.Locales)
            await _localizedEntityService.SaveLocalizedValueAsync(smsTemplate, x => x.Body, localized.Body, localized.LanguageId);
    }

    protected virtual async Task SaveStoreMappingsAsync(SmsTemplate smsTemplate, SmsTemplateModel model)
    {
        smsTemplate.LimitedToStores = model.SelectedStoreIds.Any();
        await _smsTemplateService.UpdateSmsTemplateAsync(smsTemplate);

        var existingStoreMappings = await _storeMappingService.GetStoreMappingsAsync(smsTemplate);
        var allStores = await _storeService.GetAllStoresAsync();

        foreach (var store in allStores)
        {
            if (model.SelectedStoreIds.Contains(store.Id))
            {
                if (!existingStoreMappings.Any(sm => sm.StoreId == store.Id))
                    await _storeMappingService.InsertStoreMappingAsync(smsTemplate, store.Id);
            }
            else
            {
                var mappingToDelete = existingStoreMappings.FirstOrDefault(sm => sm.StoreId == store.Id);
                if (mappingToDelete != null)
                    await _storeMappingService.DeleteStoreMappingAsync(mappingToDelete);
            }
        }
    }

    protected virtual async Task SaveAclMappingsAsync(SmsTemplate smsTemplate, SmsTemplateModel model)
    {
        smsTemplate.SubjectToAcl = model.SelectedCustomerRoleIds.Any();
        await _smsTemplateService.UpdateSmsTemplateAsync(smsTemplate);

        var existingAclRecords = await _aclService.GetAclRecordsAsync(smsTemplate);
        var allCustomerRoles = await _customerService.GetAllCustomerRolesAsync(true);

        foreach (var customerRole in allCustomerRoles)
        {
            if (model.SelectedCustomerRoleIds.Contains(customerRole.Id))
            {
                if (!existingAclRecords.Any(acl => acl.CustomerRoleId == customerRole.Id))
                    await _aclService.InsertAclRecordAsync(smsTemplate, customerRole.Id);
            }
            else
            {
                var aclToDelete = existingAclRecords.FirstOrDefault(acl => acl.CustomerRoleId == customerRole.Id);
                if (aclToDelete != null)
                    await _aclService.DeleteAclRecordAsync(aclToDelete);
            }
        }
    }

    #endregion

    #region Methods

    [CheckPermission(CorePermissionProvider.MANAGE_SMS_TEMPLATES)]
    public virtual Task<IActionResult> Index()
    {
        return Task.FromResult<IActionResult>(RedirectToAction(nameof(List)));
    }

    [CheckPermission(CorePermissionProvider.MANAGE_SMS_TEMPLATES)]
    public virtual Task<IActionResult> List()
    {
        var searchModel = _smsTemplateModelFactory.PrepareSmsTemplateSearchModel(new SmsTemplateSearchModel());
        return Task.FromResult<IActionResult>(View(searchModel));
    }

    [CheckPermission(CorePermissionProvider.MANAGE_SMS_TEMPLATES)]
    [HttpPost]
    public virtual async Task<IActionResult> List(SmsTemplateSearchModel searchModel)
    {
        var model = await _smsTemplateModelFactory.PrepareSmsTemplateListModelAsync(searchModel);
        return Json(model);
    }

    [CheckPermission(CorePermissionProvider.MANAGE_SMS_TEMPLATES)]
    public virtual async Task<IActionResult> Edit(int id)
    {
        var smsTemplate = await _smsTemplateService.GetSmsTemplateByIdAsync(id);
        if (smsTemplate == null)
            return RedirectToAction(nameof(List));

        var model = await _smsTemplateModelFactory.PrepareSmsTemplateModelAsync(null, smsTemplate);
        return View(model);
    }

    [CheckPermission(CorePermissionProvider.MANAGE_SMS_TEMPLATES)]
    [HttpPost, ParameterBasedOnFormName("save-continue", "continueEditing")]
    public virtual async Task<IActionResult> Edit(SmsTemplateModel model, bool continueEditing)
    {
        var smsTemplate = await _smsTemplateService.GetSmsTemplateByIdAsync(model.Id);
        if (smsTemplate == null)
            return RedirectToAction(nameof(List));

        if (ModelState.IsValid)
        {
            smsTemplate = model.ToEntity(smsTemplate);
            await _smsTemplateService.UpdateSmsTemplateAsync(smsTemplate);

            await UpdateLocalesAsync(smsTemplate, model);
            await SaveStoreMappingsAsync(smsTemplate, model);
            await SaveAclMappingsAsync(smsTemplate, model);

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.NopStation.Core.SmsTemplates.Updated"));

            if (!continueEditing)
                return RedirectToAction(nameof(List));

            return RedirectToAction(nameof(Edit), new { id = smsTemplate.Id });
        }

        model = await _smsTemplateModelFactory.PrepareSmsTemplateModelAsync(model, smsTemplate, true);
        return View(model);
    }

    [HttpPost, ActionName("Edit")]
    [FormValueRequired("sms-template-copy")]
    [CheckPermission(CorePermissionProvider.MANAGE_SMS_TEMPLATES)]
    public virtual async Task<IActionResult> CopyTemplate(SmsTemplateModel model)
    {
        var smsTemplate = await _smsTemplateService.GetSmsTemplateByIdAsync(model.Id);
        if (smsTemplate == null)
            return RedirectToAction(nameof(List));

        try
        {
            var newSmsTemplate = await _smsTemplateService.CopySmsTemplateAsync(smsTemplate);
            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.NopStation.Core.SmsTemplates.Copied"));

            return RedirectToAction(nameof(Edit), new { id = newSmsTemplate.Id });
        }
        catch (Exception exc)
        {
            _notificationService.ErrorNotification(exc.Message);
            return RedirectToAction(nameof(Edit), new { id = model.Id });
        }
    }

    [CheckPermission(CorePermissionProvider.MANAGE_SMS_TEMPLATES)]
    [HttpPost]
    public virtual async Task<IActionResult> Delete(int id)
    {
        var smsTemplate = await _smsTemplateService.GetSmsTemplateByIdAsync(id);
        if (smsTemplate == null)
            return RedirectToAction(nameof(List));

        await _smsTemplateService.DeleteSmsTemplateAsync(smsTemplate);
        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.NopStation.Core.SmsTemplates.Deleted"));

        return RedirectToAction(nameof(List));
    }

    #endregion
}
