using System.Text;
using Nop.Data;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Services;

/// <summary>
/// Service implementation for RFC 5545 2-way iCal calendar feed generation and external feed synchronization
/// </summary>
public class CalendarSyncService : ICalendarSyncService
{
    #region Fields

    private readonly IRepository<BookingOrderItemDetails> _orderItemDetailsRepository;
    private readonly IRepository<BookingResource> _resourceRepository;
    private readonly IHttpClientFactory _httpClientFactory;

    #endregion

    #region Ctor

    public CalendarSyncService(
        IRepository<BookingOrderItemDetails> orderItemDetailsRepository,
        IRepository<BookingResource> resourceRepository,
        IHttpClientFactory httpClientFactory)
    {
        _orderItemDetailsRepository = orderItemDetailsRepository;
        _resourceRepository = resourceRepository;
        _httpClientFactory = httpClientFactory;
    }

    #endregion

    #region Methods

    public async Task<string> GenerateICalFeedAsync(int? resourceId = null, int? configId = null)
    {
        var query = _orderItemDetailsRepository.Table
            .Where(b => b.BookingStatusId != (int)BookingStatus.Cancelled);

        if (resourceId.HasValue)
            query = query.Where(b => b.ResourceId == resourceId.Value);

        if (configId.HasValue)
            query = query.Where(b => b.BookingProductConfigId == configId.Value);

        var bookings = await query.ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("BEGIN:VCALENDAR");
        sb.AppendLine("VERSION:2.0");
        sb.AppendLine("PRODID:-//NopStation//NopCommerce Booking System Engine//EN");
        sb.AppendLine("CALSCALE:GREGORIAN");
        sb.AppendLine("METHOD:PUBLISH");

        foreach (var booking in bookings)
        {
            sb.AppendLine("BEGIN:VEVENT");
            sb.AppendLine($"UID:booking-{booking.Id}@nopstation.com");
            sb.AppendLine($"DTSTAMP:{DateTime.UtcNow:yyyyMMddTHHmmssZ}");
            sb.AppendLine($"DTSTART:{booking.StartDateTimeUtc:yyyyMMddTHHmmssZ}");
            sb.AppendLine($"DTEND:{booking.EndDateTimeUtc:yyyyMMddTHHmmssZ}");
            sb.AppendLine($"SUMMARY:Booking #{booking.OrderItemId}");
            sb.AppendLine($"DESCRIPTION:NopCommerce Booking Reservation Status: {booking.BookingStatus}");
            sb.AppendLine("STATUS:CONFIRMED");
            sb.AppendLine("END:VEVENT");
        }

        sb.AppendLine("END:VCALENDAR");
        return sb.ToString();
    }

    public async Task ImportExternalICalFeedAsync(int resourceId, string iCalUrl)
    {
        if (string.IsNullOrWhiteSpace(iCalUrl))
            return;

        var client = _httpClientFactory.CreateClient();
        var content = await client.GetStringAsync(iCalUrl);

        if (string.IsNullOrWhiteSpace(content) || !content.Contains("BEGIN:VCALENDAR"))
            return;

        // Parse VEVENT entries
        var lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        DateTime? dtStart = null;
        DateTime? dtEnd = null;
        string uid = null;

        foreach (var line in lines)
        {
            if (line.StartsWith("BEGIN:VEVENT"))
            {
                dtStart = null;
                dtEnd = null;
                uid = null;
            }
            else if (line.StartsWith("DTSTART"))
            {
                dtStart = ParseICalDate(line);
            }
            else if (line.StartsWith("DTEND"))
            {
                dtEnd = ParseICalDate(line);
            }
            else if (line.StartsWith("UID:"))
            {
                uid = line[4..].Trim();
            }
            else if (line.StartsWith("END:VEVENT"))
            {
                if (dtStart.HasValue && dtEnd.HasValue && !string.IsNullOrEmpty(uid))
                {
                    // Check if external booking already recorded
                    var existing = await _orderItemDetailsRepository.Table
                        .FirstOrDefaultAsync(b => b.ResourceId == resourceId && b.ReservationToken == uid);

                    if (existing == null)
                    {
                        var externalBooking = new BookingOrderItemDetails
                        {
                            ResourceId = resourceId,
                            StartDateTimeUtc = dtStart.Value,
                            EndDateTimeUtc = dtEnd.Value,
                            BookingStatus = BookingStatus.Confirmed,
                            ReservationToken = uid,
                            AttendeeDataJson = "{\"source\":\"External iCal Sync\"}"
                        };
                        await _orderItemDetailsRepository.InsertAsync(externalBooking);
                    }
                }
            }
        }
    }

    #endregion

    #region Utilities

    private DateTime? ParseICalDate(string line)
    {
        var colonIndex = line.IndexOf(':');
        if (colonIndex < 0) return null;
        var dateStr = line[(colonIndex + 1)..].Trim();

        if (DateTime.TryParseExact(dateStr, new[] { "yyyyMMddTHHmmssZ", "yyyyMMddTHHmmss", "yyyyMMdd" },
            System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out var dt))
        {
            return dt.ToUniversalTime();
        }

        return null;
    }

    #endregion
}
