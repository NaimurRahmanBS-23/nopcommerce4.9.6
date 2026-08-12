using Nop.Core.Domain.Orders;

namespace NopStation.Plugin.Misc.BookingSystem.Services;

public interface IBookingOrderFulfillmentService
{
    /// <summary>Creates pending booking records from cart selections / rental dates.</summary>
    Task CreatePendingBookingsAsync(Order order);

    /// <summary>Confirms bookings and issues QR passes once the order is paid.</summary>
    Task ConfirmPaidBookingsAsync(Order order);
}
