using Nop.Services.Logging;
using Nop.Services.ScheduleTasks;
using NopStation.Plugin.Misc.Core.Domains.SMS;
using NopStation.Plugin.Misc.Core.Services.SMS;

namespace NopStation.Plugin.Misc.Core.Services;

public class QueuedSmsSendTask : IScheduleTask
{
    #region Fields

    private readonly ILogger _logger;
    private readonly IQueuedSmsService _queuedSmsService;
    private readonly ISmsService _smsService;
    private readonly SmsSettings _smsSettings;

    private IDictionary<int, IDictionary<string, ISmsPlugin>> _smsPlugins = new Dictionary<int, IDictionary<string, ISmsPlugin>> ();

    #endregion

    #region Ctor

    public QueuedSmsSendTask(ILogger logger,
        IQueuedSmsService queuedSmsService,
        ISmsService smsService,
        SmsSettings smsSettings)
    {
        _logger = logger;
        _queuedSmsService = queuedSmsService;
        _smsService = smsService;
        _smsSettings = smsSettings;
    }

    #endregion

    #region Utilities

    protected virtual string AppendError(string error, int sentTries, string message)
    {
        var prefix = string.IsNullOrWhiteSpace(error) ? string.Empty : error;
        return $"{prefix}{sentTries}. {message}<br>";
    }

    protected virtual async Task<ISmsPlugin> GetMatchingPluginAsync(IDictionary<string, ISmsPlugin> pluginsLookup, string phoneNumber, string pluginSystemName = null)
    {
        if (!string.IsNullOrEmpty(pluginSystemName))
        {
            if (pluginsLookup.TryGetValue(pluginSystemName, out var smsPlugin) && await smsPlugin.ValidatePhoneNumberAsync(phoneNumber))
                return smsPlugin;
        }

        foreach (var kv in pluginsLookup)
        {
            var plugin = kv.Value;
            if (await plugin.ValidatePhoneNumberAsync(phoneNumber))
                return plugin;
        }

        return null;
    }

    protected IDictionary<string, ISmsPlugin> FilterStorePlugins(IList<ISmsPlugin> plugins, int storeId)
    {
        if (_smsPlugins.TryGetValue(storeId, out var storePlugins))
            return storePlugins;

        storePlugins = new Dictionary<string, ISmsPlugin>();
        foreach (var plugin in plugins)
        {
            if (!plugin.PluginDescriptor.LimitedToStores.Any() || plugin.PluginDescriptor.LimitedToStores.Contains(storeId))
                storePlugins[plugin.PluginDescriptor.SystemName] = plugin;
        }

        _smsPlugins[storeId] = storePlugins;
        return storePlugins;
    }

    #endregion

    #region Methods

    public async Task ExecuteAsync()
    {
        try
        {
            var plugins = await _smsService.GetActiveSmsPluginsAsync();

            var successCount = 0;
            var failureCount = 0;
            var skippedCount = 0;

            while (true)
            {
                var queuedSmsList = await _queuedSmsService.GetAllQueuedSmsAsync(
                    loadOnlyItemsToBeSent: true,
                    maxSentTries: _smsSettings.MaxSendTries,
                    pageIndex: 0,
                    pageSize: _smsSettings.MaxMessagesPerBatch);

                if (!queuedSmsList.Any())
                    return;

                foreach (var queuedSms in queuedSmsList)
                {
                    try
                    {
                        var pluginSystemName = queuedSms.ProviderSystemName;

                        var selectedPlugin = await GetMatchingPluginAsync(FilterStorePlugins(plugins, queuedSms.StoreId), queuedSms.PhoneNumber, pluginSystemName);
                        if (selectedPlugin == null)
                        {
                            queuedSms.SentTries++;
                            queuedSms.Error = AppendError(queuedSms.Error, queuedSms.SentTries, "No provider available for this phone number");
                            await _queuedSmsService.UpdateQueuedSmsAsync(queuedSms);
                            skippedCount++;
                            continue;
                        }

                        pluginSystemName = selectedPlugin.PluginDescriptor.SystemName;
                        var result = await selectedPlugin.SendSmsAsync(queuedSms.PhoneNumber, queuedSms.Body);
                        if (!result.Success)
                        {
                            queuedSms.SentTries++;
                            queuedSms.Error = AppendError(queuedSms.Error, queuedSms.SentTries, result.Exception?.Message ?? $"Failed to send SMS by provider ({pluginSystemName})");
                            await _queuedSmsService.UpdateQueuedSmsAsync(queuedSms);
                            failureCount++;
                            continue;
                        }

                        successCount++;
                        queuedSms.SentOnUtc = DateTime.UtcNow;
                        queuedSms.ExternalMessageId = result.ExternalMessageId;
                        queuedSms.SentTries++;
                        queuedSms.Error = null;
                        queuedSms.ProviderSystemName = pluginSystemName;
                        await _queuedSmsService.UpdateQueuedSmsAsync(queuedSms);
                    }
                    catch (Exception exception)
                    {
                        await _logger.ErrorAsync($"QueuedSmsSendTask: Exception while processing SMS {queuedSms.Id}", exception);
                        queuedSms.SentTries++;
                        queuedSms.Error = AppendError(queuedSms.Error, queuedSms.SentTries, $"Exception: {exception.Message}");
                        await _queuedSmsService.UpdateQueuedSmsAsync(queuedSms);
                        failureCount++;
                    }

                    if (_smsSettings.DelayBetweenMessagesMs > 0)
                        await Task.Delay(_smsSettings.DelayBetweenMessagesMs);
                }

                await _logger.InformationAsync($"QueuedSmsSendTask: Completed. Success: {successCount}, Failed: {failureCount}, Skipped: {skippedCount}");
            }
        }
        catch (Exception exception)
        {
            await _logger.ErrorAsync("QueuedSmsSendTask: Fatal error during task execution", exception);
        }
    }

    #endregion
}
