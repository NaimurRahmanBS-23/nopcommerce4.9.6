-- Default Mon–Sat 09:00–18:00 working hours (minutes from midnight)
IF COL_LENGTH('NS_Booking_ResourceSchedule', 'StartMinutes') IS NULL
  ALTER TABLE NS_Booking_ResourceSchedule ADD StartMinutes int NOT NULL CONSTRAINT DF_NS_Booking_RS_StartMinutes DEFAULT 540;
GO
IF COL_LENGTH('NS_Booking_ResourceSchedule', 'EndMinutes') IS NULL
  ALTER TABLE NS_Booking_ResourceSchedule ADD EndMinutes int NOT NULL CONSTRAINT DF_NS_Booking_RS_EndMinutes DEFAULT 1080;
GO

DELETE FROM NS_Booking_ResourceSchedule;

DECLARE @rid int;
DECLARE resource_cursor CURSOR FOR SELECT Id FROM NS_Booking_Resource WHERE Active = 1;
OPEN resource_cursor;
FETCH NEXT FROM resource_cursor INTO @rid;
WHILE @@FETCH_STATUS = 0
BEGIN
    DECLARE @dow int = 1; -- Monday (.NET DayOfWeek)
    WHILE @dow <= 6
    BEGIN
        INSERT INTO NS_Booking_ResourceSchedule (ResourceId, IsAvailable, DayOfWeek, SpecificDateUtc, StartTime, EndTime, StartMinutes, EndMinutes)
        VALUES (@rid, 1, @dow, NULL, '09:00:00', '18:00:00', 540, 1080);
        SET @dow = @dow + 1;
    END
    FETCH NEXT FROM resource_cursor INTO @rid;
END
CLOSE resource_cursor;
DEALLOCATE resource_cursor;

UPDATE NS_Booking_ProductConfig SET SlotLengthMinutes = 60
WHERE BookingTypeId IN (2, 4) AND (SlotLengthMinutes IS NULL OR SlotLengthMinutes = 0);
