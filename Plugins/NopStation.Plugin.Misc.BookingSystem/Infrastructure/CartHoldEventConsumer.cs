using Nop.Core.Domain.Orders;
using Nop.Core.Events;
using Nop.Services.Events;
using NopStation.Plugin.Misc.BookingSystem.Services;

namespace NopStation.Plugin.Misc.BookingSystem.Infrastructure;

/// <summary>
/// Releases a cart inventory hold when the shopping cart item is removed.
/// </summary>
public class CartHoldEventConsumer : IConsumer<EntityDeletedEvent<ShoppingCartItem>>
{
    private readonly IBookingService _bookingService;

    public CartHoldEventConsumer(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    public async Task HandleEventAsync(EntityDeletedEvent<ShoppingCartItem> eventMessage)
    {
        if (eventMessage?.Entity == null)
            return;

        await _bookingService.ReleaseCartHoldByShoppingCartItemIdAsync(eventMessage.Entity.Id);
    }
}
