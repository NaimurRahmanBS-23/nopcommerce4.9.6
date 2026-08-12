using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Infrastructure;
using NopStation.Plugin.Misc.BookingSystem.Services;
using NopStation.Plugin.Misc.BookingSystem.Services.Tasks;
using NopStation.Plugin.Misc.Core.Infrastructure;
using NopStation.Plugin.Misc.Core.Services;

namespace NopStation.Plugin.Misc.BookingSystem.Infrastructure;

/// <summary>
/// Registers booking system services and model factories on application startup
/// </summary>
public class PluginNopStartup : INopStartup
{
    #region Properties

    /// <summary>
    /// Gets the order of this startup configuration (runs after NopStation core)
    /// </summary>
    public int Order => 12;

    #endregion

    #region Methods

    /// <summary>
    /// Add and configure services
    /// </summary>
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddNopStationServices("NopStation.Plugin.Misc.BookingSystem");

        // Core booking services
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IWaitlistService, WaitlistService>();
        services.AddScoped<IQRScanService, QRScanService>();
        services.AddScoped<ICalendarSyncService, CalendarSyncService>();
        services.AddScoped<IWhatsAppMessagingService, WhatsAppMessagingService>();
        services.AddScoped<IBookingOrderFulfillmentService, BookingOrderFulfillmentService>();

        // Schedule tasks
        services.AddScoped<WaitlistProcessingTask>();
        services.AddScoped<UnpaidOrderHoldReleaseTask>();
        services.AddScoped<ICalSyncTask>();

        services.AddHttpClient();
    }

    /// <summary>
    /// Configure the request pipeline
    /// </summary>
    public void Configure(IApplicationBuilder application)
    {
    }

    #endregion
}
