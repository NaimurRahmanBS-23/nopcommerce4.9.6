DECLARE @langId int = (SELECT TOP 1 Id FROM Language ORDER BY Id);
DECLARE @resources TABLE (Name nvarchar(400), Value nvarchar(max));
INSERT INTO @resources(Name, Value) VALUES
(N'NopStation.Plugins.BookingSystem.Admin.Menu.ProductConfigs', N'Bookable Products'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Title', N'Bookable Products'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Hint', N'Attach booking settings to any catalog product. Only enabled configs show the booking widget on the storefront.'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.AddNew', N'Make a product bookable'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.EditDetails', N'Edit bookable product'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.BackToList', N'back to bookable products'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Added', N'The product is now bookable.'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Updated', N'The booking configuration has been updated.'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SearchProductName', N'Product name'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SearchBookingTypeId', N'Booking type'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SearchEnabledId', N'Enabled'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.ProductId', N'Product'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.BookingTypeId', N'Booking type'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.BookingTypeId.Hint', N'Rental/Accommodation use day pricing. Appointment/Event use fixed (or hourly) pricing.'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.MinDuration', N'Min duration'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.MinDuration.Hint', N'Days for Rental/Accommodation. Hours for Appointment/Event. Use 0 for no minimum.'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.MaxDuration', N'Max duration'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.MaxDuration.Hint', N'Days for Rental/Accommodation. Hours for Appointment/Event. Use 0 for no maximum.'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.LeadTimeHours', N'Lead time (hours)'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.BufferTimeMinutes', N'Buffer after booking (minutes)'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SlotLengthMinutes', N'Slot length (minutes)'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SlotLengthMinutes.Hint', N'Use 60 for appointment grids. Use 0 for day-based rental/stay.'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.AvailableQuantity', N'Available quantity'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.WaitlistEnabled', N'Enable waitlist'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.QRCodePassEnabled', N'Issue QR digital pass'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.Enabled', N'Enabled'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.Enabled.Hint', N'When enabled, the booking widget appears on this products storefront page.'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.PrepareProductForCheckout', N'Prepare product for checkout'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.PrepareProductForCheckout.Hint', N'Sets the product as rental (for start/end dates), disables shipping, and ensures min quantity is 1.'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SelectedResourceIds', N'Linked resources'),
(N'NopStation.Plugins.BookingSystem.Admin.ProductConfigs.Fields.SelectedResourceIds.Hint', N'Optional rooms, equipment, or staff assigned to this bookable product.');

MERGE LocaleStringResource AS t
USING (SELECT @langId AS LanguageId, Name, Value FROM @resources) AS s
ON t.LanguageId = s.LanguageId AND t.ResourceName = s.Name
WHEN MATCHED THEN UPDATE SET ResourceValue = s.Value
WHEN NOT MATCHED THEN INSERT (LanguageId, ResourceName, ResourceValue) VALUES (s.LanguageId, s.Name, s.Value);
