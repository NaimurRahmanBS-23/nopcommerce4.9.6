namespace NopStation.Plugin.Misc.BookingSystem.Models;

public class BookingSlotInfo
{
    public DateTime StartUtc { get; set; }

    public DateTime EndUtc { get; set; }

    public int Capacity { get; set; }

    public int BookedQuantity { get; set; }

    public int Remaining => Math.Max(0, Capacity - BookedQuantity);

    public bool IsAvailable => Remaining > 0;
}
