-- Products for each booking type
UPDATE Product SET
  Name = N'E-Bike Daily Rental',
  ShortDescription = N'Rent an e-bike by the day. Helmet and damage waiver available as add-ons.',
  FullDescription = N'<p>Book our city e-bike for daily rentals. Choose your pickup and return times below.</p>',
  Sku = N'BOOK-RENTAL-EBIKE',
  Price = 45.00,
  IsRental = 1,
  RentalPriceLength = 1,
  IsShipEnabled = 0,
  IsFreeShipping = 1,
  Published = 1,
  Deleted = 0,
  VisibleIndividually = 1,
  UpdatedOnUtc = GETUTCDATE()
WHERE Id = 1;

UPDATE Product SET
  Name = N'Dr. Smith Consultation',
  ShortDescription = N'Book a medical consultation appointment with Dr. Smith.',
  FullDescription = N'<p>30-120 minute appointment slots with Dr. Smith.</p>',
  Sku = N'BOOK-APPT-DRSMITH',
  Price = 80.00,
  IsRental = 1,
  RentalPriceLength = 1,
  IsShipEnabled = 0,
  IsFreeShipping = 1,
  Published = 1,
  Deleted = 0,
  VisibleIndividually = 1,
  UpdatedOnUtc = GETUTCDATE()
WHERE Id = 2;

UPDATE Product SET
  Name = N'Seaside Suite Stay',
  ShortDescription = N'Overnight accommodation in our seaside suite.',
  FullDescription = N'<p>Book nights in the seaside suite. Breakfast add-on available.</p>',
  Sku = N'BOOK-ACCOM-SUITE',
  Price = 150.00,
  IsRental = 1,
  RentalPriceLength = 1,
  IsShipEnabled = 0,
  IsFreeShipping = 1,
  Published = 1,
  Deleted = 0,
  VisibleIndividually = 1,
  UpdatedOnUtc = GETUTCDATE()
WHERE Id = 3;

UPDATE Product SET
  Name = N'Cooking Class Experience',
  ShortDescription = N'Ticketed cooking class event with optional wine pairing.',
  FullDescription = N'<p>Join our chef-led cooking class. Select your session time below.</p>',
  Sku = N'BOOK-EVENT-COOKING',
  Price = 55.00,
  IsRental = 1,
  RentalPriceLength = 1,
  IsShipEnabled = 0,
  IsFreeShipping = 1,
  Published = 1,
  Deleted = 0,
  VisibleIndividually = 1,
  UpdatedOnUtc = GETUTCDATE()
WHERE Id = 4;

-- Friendly slugs
UPDATE UrlRecord SET Slug = N'e-bike-daily-rental', IsActive = 1 WHERE EntityName = N'Product' AND EntityId = 1;
UPDATE UrlRecord SET Slug = N'doctor-consultation-appointment', IsActive = 1 WHERE EntityName = N'Product' AND EntityId = 2;
UPDATE UrlRecord SET Slug = N'seaside-suite-stay', IsActive = 1 WHERE EntityName = N'Product' AND EntityId = 3;
UPDATE UrlRecord SET Slug = N'cooking-class-event', IsActive = 1 WHERE EntityName = N'Product' AND EntityId = 4;

-- Fix resource types
UPDATE NS_Booking_Resource SET Name = N'E-Bike #1', ResourceTypeId = 1, Quantity = 3, Location = N'Front Desk', Active = 1 WHERE Id = 5;
UPDATE NS_Booking_Resource SET Name = N'Meeting Room A', ResourceTypeId = 2, Quantity = 10, Location = N'Floor 2', Active = 1 WHERE Id = 4;
UPDATE NS_Booking_Resource SET Name = N'Dr. Smith', ResourceTypeId = 3, Quantity = 1, Location = N'Clinic Room 3', Active = 1 WHERE Id = 6;

IF NOT EXISTS (SELECT 1 FROM NS_Booking_Resource WHERE Name = N'Seaside Suite')
  INSERT INTO NS_Booking_Resource (Name, ResourceTypeId, Quantity, Capacity, ExternalICalUrl, Sku, Location, Active)
  VALUES (N'Seaside Suite', 2, 1, 1, NULL, N'SUITE-01', N'Coast Wing', 1);

IF NOT EXISTS (SELECT 1 FROM NS_Booking_Resource WHERE Name = N'Cooking Studio')
  INSERT INTO NS_Booking_Resource (Name, ResourceTypeId, Quantity, Capacity, ExternalICalUrl, Sku, Location, Active)
  VALUES (N'Cooking Studio', 2, 12, 12, NULL, N'STUDIO-01', N'Kitchen Lab', 1);

-- Remove leftover sample attributes / min qty that block AddToCart
DELETE FROM ProductAttributeValue WHERE ProductAttributeMappingId IN (SELECT Id FROM Product_ProductAttribute_Mapping WHERE ProductId BETWEEN 1 AND 4);
DELETE FROM Product_ProductAttribute_Mapping WHERE ProductId BETWEEN 1 AND 4;
UPDATE Product SET OrderMinimumQuantity = 1, OrderMaximumQuantity = 10000, ManageInventoryMethodId = 0, StockQuantity = 1000, DisplayStockAvailability = 0 WHERE Id BETWEEN 1 AND 4;

-- Product configs (LeadTimeHours=0 so demos can book soon)
UPDATE NS_Booking_ProductConfig SET
  BookingTypeId = 1, MinDuration = 1, MaxDuration = 14, LeadTimeHours = 0,
  BufferTimeMinutes = 30, SlotLengthMinutes = 0, AvailableQuantity = 3,
  WaitlistEnabled = 1, QRCodePassEnabled = 1, Enabled = 1
WHERE ProductId = 1;

IF NOT EXISTS (SELECT 1 FROM NS_Booking_ProductConfig WHERE ProductId = 2)
  INSERT INTO NS_Booking_ProductConfig (ProductId, BookingTypeId, MinDuration, MaxDuration, LeadTimeHours, BufferTimeMinutes, SlotLengthMinutes, AvailableQuantity, WaitlistEnabled, QRCodePassEnabled, Enabled)
  VALUES (2, 2, 1, 2, 0, 15, 60, 1, 1, 1, 1);
ELSE
  UPDATE NS_Booking_ProductConfig SET BookingTypeId=2, MinDuration=1, MaxDuration=2, LeadTimeHours=0, BufferTimeMinutes=15, SlotLengthMinutes=60, AvailableQuantity=1, WaitlistEnabled=1, QRCodePassEnabled=1, Enabled=1 WHERE ProductId=2;

IF NOT EXISTS (SELECT 1 FROM NS_Booking_ProductConfig WHERE ProductId = 3)
  INSERT INTO NS_Booking_ProductConfig (ProductId, BookingTypeId, MinDuration, MaxDuration, LeadTimeHours, BufferTimeMinutes, SlotLengthMinutes, AvailableQuantity, WaitlistEnabled, QRCodePassEnabled, Enabled)
  VALUES (3, 3, 1, 14, 0, 60, 0, 1, 1, 1, 1);
ELSE
  UPDATE NS_Booking_ProductConfig SET BookingTypeId=3, MinDuration=1, MaxDuration=14, LeadTimeHours=0, BufferTimeMinutes=60, SlotLengthMinutes=0, AvailableQuantity=1, WaitlistEnabled=1, QRCodePassEnabled=1, Enabled=1 WHERE ProductId=3;

IF NOT EXISTS (SELECT 1 FROM NS_Booking_ProductConfig WHERE ProductId = 4)
  INSERT INTO NS_Booking_ProductConfig (ProductId, BookingTypeId, MinDuration, MaxDuration, LeadTimeHours, BufferTimeMinutes, SlotLengthMinutes, AvailableQuantity, WaitlistEnabled, QRCodePassEnabled, Enabled)
  VALUES (4, 4, 1, 4, 0, 30, 60, 12, 1, 1, 1);
ELSE
  UPDATE NS_Booking_ProductConfig SET BookingTypeId=4, MinDuration=1, MaxDuration=4, LeadTimeHours=0, BufferTimeMinutes=30, SlotLengthMinutes=60, AvailableQuantity=12, WaitlistEnabled=1, QRCodePassEnabled=1, Enabled=1 WHERE ProductId=4;

-- Resource mappings
DELETE FROM NS_Booking_ResourceMapping;
INSERT INTO NS_Booking_ResourceMapping (BookingProductConfigId, ResourceId)
SELECT c.Id, r.Id FROM NS_Booking_ProductConfig c CROSS JOIN NS_Booking_Resource r
WHERE (c.ProductId = 1 AND r.Name = N'E-Bike #1')
   OR (c.ProductId = 2 AND r.Name = N'Dr. Smith')
   OR (c.ProductId = 3 AND r.Name = N'Seaside Suite')
   OR (c.ProductId = 4 AND r.Name = N'Cooking Studio');

-- Clear old addons and seed per type
DELETE FROM NS_Booking_AddonExtra;
INSERT INTO NS_Booking_AddonExtra (BookingProductConfigId, Name, Price, BillingTypeId, IsRequired, DisplayOrder)
SELECT c.Id, v.Name, v.Price, v.BillingTypeId, v.IsRequired, v.DisplayOrder
FROM NS_Booking_ProductConfig c
CROSS APPLY (VALUES
  (1, N'Helmet', 5.00, 1, 0, 1),
  (1, N'Damage Waiver', 15.00, 1, 0, 2),
  (2, N'Express Slot', 20.00, 1, 0, 1),
  (3, N'Breakfast Buffet', 25.00, 2, 0, 1),
  (3, N'Late Checkout', 40.00, 1, 0, 2),
  (4, N'Wine Pairing', 18.00, 1, 0, 1)
) v(ProductId, Name, Price, BillingTypeId, IsRequired, DisplayOrder)
WHERE c.ProductId = v.ProductId;

-- Schedule columns if missing
IF COL_LENGTH('NS_Booking_ResourceSchedule', 'StartTime') IS NULL
  ALTER TABLE NS_Booking_ResourceSchedule ADD StartTime time NOT NULL CONSTRAINT DF_NS_Booking_ResourceSchedule_StartTime DEFAULT '00:00';
IF COL_LENGTH('NS_Booking_ResourceSchedule', 'EndTime') IS NULL
  ALTER TABLE NS_Booking_ResourceSchedule ADD EndTime time NOT NULL CONSTRAINT DF_NS_Booking_ResourceSchedule_EndTime DEFAULT '23:59:59';

SELECT Id, Name, Price, IsRental, Sku FROM Product WHERE Id BETWEEN 1 AND 4;
SELECT Id, ProductId, BookingTypeId, MinDuration, MaxDuration, LeadTimeHours, Enabled FROM NS_Booking_ProductConfig;
SELECT m.Id, c.ProductId, r.Name AS ResourceName FROM NS_Booking_ResourceMapping m
JOIN NS_Booking_ProductConfig c ON c.Id = m.BookingProductConfigId
JOIN NS_Booking_Resource r ON r.Id = m.ResourceId;
SELECT a.Id, c.ProductId, a.Name, a.Price FROM NS_Booking_AddonExtra a
JOIN NS_Booking_ProductConfig c ON c.Id = a.BookingProductConfigId;
SELECT EntityId, Slug FROM UrlRecord WHERE EntityName='Product' AND EntityId BETWEEN 1 AND 4;
