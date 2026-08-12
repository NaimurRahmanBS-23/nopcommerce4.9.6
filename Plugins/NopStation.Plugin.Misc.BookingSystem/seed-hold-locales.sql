DECLARE @lang int = (SELECT TOP 1 Id FROM Language ORDER BY Id);

MERGE LocaleStringResource AS t
USING (VALUES
    (@lang, N'NopStation.Plugins.BookingSystem.Cart.HoldTitle', N'Pay before the timer on each booking runs out'),
    (@lang, N'NopStation.Plugins.BookingSystem.Cart.HoldLineHint', N'Each booking shows a timer. Place and pay the order before it expires or that slot will be released.'),
    (@lang, N'NopStation.Plugins.BookingSystem.Cart.HoldWarning', N'If you do not place the order and pay within {0} minutes, this booking will be released and someone else can take the slot.'),
    (@lang, N'NopStation.Plugins.BookingSystem.Cart.HoldExpired', N'This booking has expired and the slot was released. Please book again.'),
    (@lang, N'NopStation.Plugins.BookingSystem.Cart.HoldExpiredWithLink', N'This booking has expired and the slot was released. <a href="{0}">Book again</a>'),
    (@lang, N'NopStation.Plugins.BookingSystem.Cart.HoldExpiredTitle', N'A booking hold has expired'),
    (@lang, N'NopStation.Plugins.BookingSystem.Cart.HoldExpiredBanner', N'A booking in your cart has expired and that slot was released. Book again from the product page.'),
    (@lang, N'NopStation.Plugins.BookingSystem.Product.HoldTitle', N'Complete payment in time'),
    (@lang, N'NopStation.Plugins.BookingSystem.Product.HoldActiveTitle', N'Your slot is on hold'),
    (@lang, N'NopStation.Plugins.BookingSystem.Product.HoldActive', N'Place and pay the order before this timer ends, or the booking will be released.'),
    (@lang, N'NopStation.Plugins.BookingSystem.Product.HoldExpiredTitle', N'This booking hold has expired'),
    (@lang, N'NopStation.Plugins.BookingSystem.Product.HoldExpired', N'The slot was released. Book again to reserve it.'),
    (@lang, N'NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.ShowBookedTimeSlots', N'Show booked times'),
    (@lang, N'NopStation.Plugins.BookingSystem.Admin.Configuration.Fields.ShowBookedTimeSlots.Hint', N'When enabled, fully booked times still appear on the calendar marked as Booked. When disabled, booked times are hidden and only open times are listed.')
) AS s (LanguageId, ResourceName, ResourceValue)
ON t.LanguageId = s.LanguageId AND t.ResourceName = s.ResourceName
WHEN MATCHED THEN UPDATE SET ResourceValue = s.ResourceValue
WHEN NOT MATCHED THEN INSERT (LanguageId, ResourceName, ResourceValue)
VALUES (s.LanguageId, s.ResourceName, s.ResourceValue);
