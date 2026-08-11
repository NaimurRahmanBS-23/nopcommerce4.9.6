using Microsoft.AspNetCore.Mvc;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;
using NopStation.Plugin.Misc.Core.Domains;
using NopStation.Plugin.Misc.Core.Infrastructure;
using NopStation.Plugin.Misc.Core.Models;
using NopStation.Plugin.Misc.Core.Services;
using NopStation.Plugin.Misc.Core.Filters;

namespace NopStation.Plugin.Misc.Core.Areas.Admin.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
public class NopStationLicenseController : BasePluginController
{
    private readonly ILicenseService _licenseService;
    private readonly INotificationService _notificationService;
    private readonly ILocalizationService _localizationService;

    public NopStationLicenseController(ILicenseService licenseService,
        INotificationService notificationService,
        ILocalizationService localizationService,
        IPermissionService permissionService)
    {
        _licenseService = licenseService;
        _notificationService = notificationService;
        _localizationService = localizationService;
    }

    [CheckPermission(CorePermissionProvider.MANAGE_LICENSE)]
    public IActionResult License()
    {
        return View(new LicenseModel());
    }

    [EditAccess, HttpPost]
    [CheckPermission(CorePermissionProvider.MANAGE_LICENSE)]
    public async Task<IActionResult> License(LicenseModel model)
    {
        var result = _licenseService.VerifyProductKey(model.LicenseString);

        switch (result)
        {
            case KeyVerificationResult.InvalidProductKey:
                _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.NopStation.Core.License.InvalidProductKey"));
                return View(model);
            case KeyVerificationResult.InvalidProduct:
                _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.NopStation.Core.License.InvalidProduct"));
                return View(model);
            case KeyVerificationResult.InvalidForDomain:
                _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.NopStation.Core.License.InvalidForDomain"));
                return View(model);
            case KeyVerificationResult.InvalidForNOPVersion:
                _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.NopStation.Core.License.InvalidForNOPVersion"));
                return View(model);
            case KeyVerificationResult.Valid:
                await _licenseService.InsertLicenseAsync(new License()
                {
                    Key = model.LicenseString
                });
                _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.NopStation.Core.License.Saved"));

                return RedirectToAction(nameof(License));
            default:
                return RedirectToAction(nameof(License));
        }
    }
}
