using Nop.Services.Customers;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Stores;
using Nop.Web.Areas.Admin.Infrastructure.Mapper.Extensions;
using Nop.Web.Framework.Models.Extensions;
using NopStation.Plugin.Misc.Core.Areas.Admin.Models.SMS;
using NopStation.Plugin.Misc.Core.Domains.SMS;
using NopStation.Plugin.Misc.Core.Services.SMS;

namespace NopStation.Plugin.Misc.Core.Areas.Admin.Factories;

public class QueuedSmsModelFactory : IQueuedSmsModelFactory
{
    #region Fields

    private readonly IDateTimeHelper _dateTimeHelper;
    private readonly ILocalizationService _localizationService;
    private readonly IQueuedSmsService _queuedSmsService;
    private readonly ICustomerService _customerService;
    private readonly IStoreService _storeService;

    #endregion

    #region Ctor

    public QueuedSmsModelFactory(IDateTimeHelper dateTimeHelper,
        ILocalizationService localizationService,
        IQueuedSmsService queuedSmsService,
        ICustomerService customerService,
        IStoreService storeService)
    {
        _dateTimeHelper = dateTimeHelper;
        _localizationService = localizationService;
        _queuedSmsService = queuedSmsService;
        _customerService = customerService;
        _storeService = storeService;
    }

    #endregion

    #region Methods

    public virtual QueuedSmsSearchModel PrepareQueuedSmsSearchModel(QueuedSmsSearchModel searchModel)
    {
        ArgumentNullException.ThrowIfNull(searchModel);

        searchModel.SearchMaxSentTries = 10;
        searchModel.SetGridPageSize();

        return searchModel;
    }

    public virtual async Task<QueuedSmsListModel> PrepareQueuedSmsListModelAsync(QueuedSmsSearchModel searchModel)
    {
        ArgumentNullException.ThrowIfNull(searchModel);

        var startDateValue = !searchModel.SearchStartDate.HasValue ? null
            : (DateTime?)_dateTimeHelper.ConvertToUtcTime(searchModel.SearchStartDate.Value, await _dateTimeHelper.GetCurrentTimeZoneAsync());
        var endDateValue = !searchModel.SearchEndDate.HasValue ? null
            : (DateTime?)_dateTimeHelper.ConvertToUtcTime(searchModel.SearchEndDate.Value, await _dateTimeHelper.GetCurrentTimeZoneAsync()).AddDays(1);

        var queuedSmss = await _queuedSmsService.GetAllQueuedSmsAsync(searchModel.SearchLoadNotSent,
            searchModel.SearchMaxSentTries, searchModel.SearchPhoneNumber,
            startDateValue, endDateValue,
            searchModel.Page - 1, searchModel.PageSize);

        var model = new QueuedSmsListModel().PrepareToGridAsync(searchModel, queuedSmss, () =>
        {
            return queuedSmss.SelectAwait(async queuedSms =>
            {
                return await PrepareQueuedSmsModelAsync(null, queuedSms, false);
            });
        });

        return await model;
    }

    public virtual async Task<QueuedSmsModel> PrepareQueuedSmsModelAsync(QueuedSmsModel model,
        QueuedSms queuedSms, bool excludeProperties = false)
    {
        if (queuedSms != null)
        {
            model = model ?? queuedSms.ToModel<QueuedSmsModel>();
            model.CreatedOn = await _dateTimeHelper.ConvertToUserTimeAsync(queuedSms.CreatedOnUtc, DateTimeKind.Utc);
            if (queuedSms.SentOnUtc.HasValue)
                model.SentOn = await _dateTimeHelper.ConvertToUserTimeAsync(queuedSms.SentOnUtc.Value, DateTimeKind.Utc);

            if (!string.IsNullOrWhiteSpace(model.Body))
                model.Body = model.Body.Replace(Environment.NewLine, "<br />");

            if (!queuedSms.CustomerId.HasValue ||
                queuedSms.CustomerId == 0)
            {
                model.CustomerName = await _localizationService.GetResourceAsync("Admin.NopStation.Core.QueuedSms.All");
            }
            else
            {
                var customer = await _customerService.GetCustomerByIdAsync(queuedSms.CustomerId.Value);
                if (customer == null)
                {
                    model.CustomerId = 0;
                    model.CustomerName = await _localizationService.GetResourceAsync("Admin.NopStation.Core.QueuedSms.Unknown");
                }
                else if (await _customerService.IsRegisteredAsync(customer))
                    model.CustomerName = customer.Email;
                else
                    model.CustomerName = "Guest";
            }

            var store = await _storeService.GetStoreByIdAsync(queuedSms.StoreId);
            if (store != null)
                model.StoreName = store.Name;
        }

        _ = excludeProperties;

        return model;
    }

    #endregion
}
