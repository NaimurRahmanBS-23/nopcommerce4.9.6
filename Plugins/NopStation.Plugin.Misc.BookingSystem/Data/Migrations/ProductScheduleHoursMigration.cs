using FluentMigrator;
using Nop.Data.Extensions;
using Nop.Data.Migrations;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Data.Migrations;

[NopSchemaMigration("2026-08-17 20:40:00", "NopStation Booking System product hours and schedule shortcuts")]
public class ProductScheduleHoursMigration : Migration
{
    public override void Up()
    {
        if (!Schema.Table("NS_Booking_SchedulePreset").Exists())
            Create.TableFor<BookingSchedulePreset>();

        if (!Schema.Table("NS_Booking_ScheduleHour").Exists())
            Create.TableFor<BookingScheduleHour>();
    }

    public override void Down()
    {
        if (Schema.Table("NS_Booking_ScheduleHour").Exists())
            Delete.Table("NS_Booking_ScheduleHour");

        if (Schema.Table("NS_Booking_SchedulePreset").Exists())
            Delete.Table("NS_Booking_SchedulePreset");
    }
}
