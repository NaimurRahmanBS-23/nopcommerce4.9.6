using FluentMigrator;
using Nop.Data.Extensions;
using Nop.Data.Migrations;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Data.Migrations;

[NopSchemaMigration("2026-08-11 17:00:00", "NopStation Booking System cart inventory holds")]
public class CartHoldMigration : Migration
{
    public override void Up()
    {
        if (!Schema.Table("NS_Booking_CartHold").Exists())
            Create.TableFor<BookingCartHold>();
    }

    public override void Down()
    {
        if (Schema.Table("NS_Booking_CartHold").Exists())
            Delete.Table("NS_Booking_CartHold");
    }
}
