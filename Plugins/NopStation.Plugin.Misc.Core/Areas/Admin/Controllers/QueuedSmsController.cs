using Microsoft.AspNetCore.Mvc;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;
using NopStation.Plugin.Misc.Core.Areas.Admin.Factories;
using NopStation.Plugin.Misc.Core.Areas.Admin.Models.SMS;
using NopStation.Plugin.Misc.Core.Controllers;
using NopStation.Plugin.Misc.Core.Services.SMS;

namespace NopStation.Plugin.Misc.Core.Areas.Admin.Controllers;

public class QueuedSmsController : NopStationAdminController
{
    #region Fields

    private readonly IQueuedSmsService _queuedSmsService;
    private readonly IQueuedSmsModelFactory _queuedSmsModelFactory;
    private readonly ISmsService _smsService;
    private readonly ILocalizationService _localizationService;
    private readonly INotificationService _notificationService;
    private readonly ICustomerService _customerService;

    #endregion

    #region Ctor

    public QueuedSmsController(IQueuedSmsService queuedSmsService,
        IQueuedSmsModelFactory queuedSmsModelFactory,
        ISmsService smsService,
        ILocalizationService localizationService,
        INotificationService notificationService,
        ICustomerService customerService)
    {
        _queuedSmsService = queuedSmsService;
        _queuedSmsModelFactory = queuedSmsModelFactory;
        _smsService = smsService;
        _localizationService = localizationService;
        _notificationService = notificationService;
        _customerService = customerService;
    }

    #endregion

    #region Methods

    [CheckPermission(CorePermissionProvider.MANAGE_SMS_QUEUE)]
    public virtual Task<IActionResult> Index()
    {
        return Task.FromResult<IActionResult>(RedirectToAction(nameof(List)));
    }

    [CheckPermission(CorePermissionProvider.MANAGE_SMS_QUEUE)]
    public virtual Task<IActionResult> List()
    {
        var searchModel = _queuedSmsModelFactory.PrepareQueuedSmsSearchModel(new QueuedSmsSearchModel());
        return Task.FromResult<IActionResult>(View(searchModel));
    }

    [CheckPermission(CorePermissionProvider.MANAGE_SMS_QUEUE)]
    [HttpPost]
    public virtual async Task<IActionResult> List(QueuedSmsSearchModel searchModel)
    {
        var model = await _queuedSmsModelFactory.PrepareQueuedSmsListModelAsync(searchModel);
        return Json(model);
    }

    [CheckPermission(CorePermissionProvider.MANAGE_SMS_QUEUE)]
    public virtual async Task<IActionResult> View(int id)
    {
        var queuedSms = await _queuedSmsService.GetQueuedSmsByIdAsync(id);
        if (queuedSms == null)
            return RedirectToAction(nameof(List));

        var model = await _queuedSmsModelFactory.PrepareQueuedSmsModelAsync(null, queuedSms);
        return View(model);
    }

    [CheckPermission(CorePermissionProvider.MANAGE_SMS_QUEUE)]
    [HttpPost]
    public virtual async Task<IActionResult> Delete(int id)
    {
        var queuedSms = await _queuedSmsService.GetQueuedSmsByIdAsync(id);
        if (queuedSms == null)
            return RedirectToAction(nameof(List));

        await _queuedSmsService.DeleteQueuedSmsAsync(queuedSms);
        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.NopStation.Core.QueuedSms.Deleted"));

        return RedirectToAction(nameof(List));
    }

    [CheckPermission(CorePermissionProvider.MANAGE_SMS_QUEUE)]
    [HttpPost]
    public virtual async Task<IActionResult> DeleteSelected(ICollection<int> selectedIds)
    {
        if (selectedIds == null || !selectedIds.Any())
            return NoContent();

        foreach (var id in selectedIds)
        {
            var queuedSms = await _queuedSmsService.GetQueuedSmsByIdAsync(id);
            if (queuedSms != null)
                await _queuedSmsService.DeleteQueuedSmsAsync(queuedSms);
        }

        return Json(new { Result = true });
    }

    [HttpPost, ActionName("List")]
    [FormValueRequired("delete-all")]
    [CheckPermission(CorePermissionProvider.MANAGE_SMS_QUEUE)]
    public virtual async Task<IActionResult> DeleteAll()
    {
        await _queuedSmsService.DeleteAllAsync();
        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.NopStation.Core.QueuedSms.DeletedAll"));

        return RedirectToAction(nameof(List));
    }

    [CheckPermission(CorePermissionProvider.MANAGE_SMS_QUEUE)]
    [HttpPost]
    public virtual async Task<IActionResult> RequeueSelected(int[] selectedIds)
    {
        if (selectedIds == null || selectedIds.Length == 0)
            return NoContent();

        var queuedSmsList = await _queuedSmsService.GetQueuedSmsByIdsAsync(selectedIds);
        if (!queuedSmsList.Any())
            return NotFound();

        foreach (var queuedSms in queuedSmsList)
        {
            var newQueuedSms = new Domains.SMS.QueuedSms
            {
                PhoneNumber = queuedSms.PhoneNumber,
                Body = queuedSms.Body,
                CustomerId = queuedSms.CustomerId,
                StoreId = queuedSms.StoreId,
                ProviderSystemName = queuedSms.ProviderSystemName,
                CreatedOnUtc = DateTime.UtcNow
            };
            await _queuedSmsService.InsertQueuedSmsAsync(newQueuedSms);
        }

        return Json(new { Result = true });
    }

    [CheckPermission(CorePermissionProvider.MANAGE_SMS_QUEUE)]
    [HttpPost]
    public virtual async Task<IActionResult> Resend(int id)
    {
        var queuedSms = await _queuedSmsService.GetQueuedSmsByIdAsync(id);
        if (queuedSms == null)
            return RedirectToAction(nameof(List));

        try
        {
            var result = string.IsNullOrWhiteSpace(queuedSms.ProviderSystemName)
                ? await _smsService.SendSmsAsync(queuedSms.PhoneNumber, queuedSms.Body, storeId: queuedSms.StoreId)
                : await _smsService.SendSmsAsync(queuedSms.PhoneNumber, queuedSms.Body, queuedSms.ProviderSystemName, storeId: queuedSms.StoreId);

            if (result.Success)
            {
                queuedSms.SentOnUtc = DateTime.UtcNow;
                queuedSms.ExternalMessageId = result.ExternalMessageId;
                queuedSms.SentTries++;
                await _queuedSmsService.UpdateQueuedSmsAsync(queuedSms);

                _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.NopStation.Core.QueuedSms.Resent"));
            }
            else
            {
                queuedSms.SentTries++;
                queuedSms.Error = string.Concat(queuedSms.Error, queuedSms.SentTries, ". ", result.Message, "<br>");
                await _queuedSmsService.UpdateQueuedSmsAsync(queuedSms);

                _notificationService.ErrorNotification($"{await _localizationService.GetResourceAsync("Admin.NopStation.Core.QueuedSms.ResendFailed")}: {result.Message}");
            }
        }
        catch (Exception exception)
        {
            queuedSms.SentTries++;
            queuedSms.Error = string.Concat(queuedSms.Error, queuedSms.SentTries, ". ", exception.Message, "<br>");
            await _queuedSmsService.UpdateQueuedSmsAsync(queuedSms);

            _notificationService.ErrorNotification($"{await _localizationService.GetResourceAsync("Admin.NopStation.Core.QueuedSms.ResendFailed")}: {exception.Message}");
        }

        return RedirectToAction(nameof(View), new { id });
    }

    #endregion
}
