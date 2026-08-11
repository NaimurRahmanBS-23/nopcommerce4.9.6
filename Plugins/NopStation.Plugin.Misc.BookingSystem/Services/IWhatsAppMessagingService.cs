using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Services;

/// <summary>
/// Service interface for 2-way WhatsApp & SMS automated alerts (instant QR pass delivery, 24h pre-arrival alerts, waitlist invites)
/// </summary>
public interface IWhatsAppMessagingService
{
    /// <summary>
    /// Sends instant WhatsApp/SMS notification with QR Ticket pass link upon order completion
    /// </summary>
    Task SendInstantPassAlertAsync(QRCodePass pass, string customerPhone);

    /// <summary>
    /// Sends pre-arrival alert 24 hours prior to appointment with a 1-click reschedule link
    /// </summary>
    Task SendPreArrivalAlertAsync(BookingOrderItemDetails booking, string customerPhone);

    /// <summary>
    /// Sends urgent WhatsApp alert when a full slot opens up to the #1 waitlisted customer
    /// </summary>
    Task SendWaitlistInviteAlertAsync(BookingWaitlistEntry entry);
}
