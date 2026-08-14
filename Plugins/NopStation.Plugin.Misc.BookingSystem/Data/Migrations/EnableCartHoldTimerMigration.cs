using FluentMigrator;
using Nop.Data.Migrations;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Data.Migrations;

[NopSchemaMigration("2026-08-14 20:00:00", "NopStation Booking System per-product cart hold timer")]
public class EnableCartHoldTimerMigration : Migration
{
    public override void Up()
    {
        const string tableName = "NS_Booking_ProductConfig";
        var columnName = nameof(BookingProductConfig.EnableCartHoldTimer);

        if (Schema.Table(tableName).Exists() && !Schema.Table(tableName).Column(columnName).Exists())
        {
            Alter.Table(tableName)
                .AddColumn(columnName)
                .AsBoolean()
                .NotNullable()
                .WithDefaultValue(true);
        }
    }

    public override void Down()
    {
        const string tableName = "NS_Booking_ProductConfig";
        var columnName = nameof(BookingProductConfig.EnableCartHoldTimer);

        if (Schema.Table(tableName).Exists() && Schema.Table(tableName).Column(columnName).Exists())
            Delete.Column(columnName).FromTable(tableName);
    }
}
