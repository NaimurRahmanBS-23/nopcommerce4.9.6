using Nop.Web.Framework.Models;

namespace NopStation.Plugin.Misc.BookingSystem.Models;

public record CustomerBookingListModel : BaseNopModel
{
    public List<CustomerBookingItemModel> Bookings { get; set; } = new();

    public List<CustomerWaitlistItemModel> Waitlist { get; set; } = new();
}

public record CustomerWaitlistItemModel
{
    public string ProductName { get; set; }
    public string ProductUrl { get; set; }
    public string SlotSummary { get; set; }
    public string Status { get; set; }
    public string StatusCss { get; set; }
    public string ClaimUrl { get; set; }
}

public record CustomerBookingItemModel
{
    public int OrderItemId { get; set; }
    public int OrderId { get; set; }
    public string ProductName { get; set; }
    public DateTime StartDateTimeUtc { get; set; }
    public DateTime EndDateTimeUtc { get; set; }
    public string RescheduleStartLocal { get; set; }
    public string RescheduleEndLocal { get; set; }
    public string BookingStatus { get; set; }
    public string PassGuid { get; set; }
    public bool CanReschedule { get; set; }
    public int BookingId { get; set; }
    public string BookingTypeName { get; set; }
    public int GuestCount { get; set; }
    public int Quantity { get; set; } = 1;
    public string SlotSummary { get; set; }
    public string ProductUrl { get; set; }
    public string OrderUrl { get; set; }
    public bool CanCancel { get; set; }
    public bool UsesTimeSlots { get; set; }
    public string StatusCss { get; set; }
}

public record DigitalPassModel : BaseNopModel
{
    public string PassGuid { get; set; }
    public string OrderId { get; set; }
    public string ProductName { get; set; }
    public string CustomerName { get; set; }
    public DateTime StartDateTimeUtc { get; set; }
    public DateTime EndDateTimeUtc { get; set; }
    public string PassStatus { get; set; }
    public string QrCodeDataUrl { get; set; }
    public string EncryptedSignature { get; set; }
    public string SlotSummary { get; set; }
    public string BookingTypeName { get; set; }
}
