using FluentMigrator;
using Nop.Data.Extensions;
using Nop.Data.Migrations;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Data.Migrations;

/// <summary>
/// Database schema migration for NopStation Booking System
/// </summary>
[NopMigration("2026-07-30 00:00:00", "NopStation Booking System schema migration", MigrationProcessType.Installation)]
public class SchemaMigration : AutoReversingMigration
{
    public override void Up()
    {
        // 1. Product Config
        if (!Schema.Table("NS_Booking_ProductConfig").Exists())
        {
            Create.TableFor<BookingProductConfig>();
        }

        // 2. Resource
        if (!Schema.Table("NS_Booking_Resource").Exists())
        {
            Create.TableFor<BookingResource>();
        }

        // 3. Resource Mapping
        if (!Schema.Table("NS_Booking_ResourceMapping").Exists())
        {
            Create.TableFor<BookingResourceMapping>();
        }

        // 4. Resource Schedule
        if (!Schema.Table("NS_Booking_ResourceSchedule").Exists())
        {
            Create.TableFor<ResourceSchedule>();
        }

        // 5. Price Rule
        if (!Schema.Table("NS_Booking_PriceRule").Exists())
        {
            Create.TableFor<BookingPriceRule>();
        }

        // 6. Addon Extra
        if (!Schema.Table("NS_Booking_AddonExtra").Exists())
        {
            Create.TableFor<BookingAddonExtra>();
        }

        // 7. Waitlist Entry
        if (!Schema.Table("NS_Booking_WaitlistEntry").Exists())
        {
            Create.TableFor<BookingWaitlistEntry>();
        }

        // 8. Order Item Details
        if (!Schema.Table("NS_Booking_OrderItemDetails").Exists())
        {
            Create.TableFor<BookingOrderItemDetails>();
        }

        // 9. QR Pass
        if (!Schema.Table("NS_Booking_QRCodePass").Exists())
        {
            Create.TableFor<QRCodePass>();
        }

        // 10. Scan Log
        if (!Schema.Table("NS_Booking_ScanLog").Exists())
        {
            Create.TableFor<ScanLog>();
        }

        // 11. Cart inventory holds
        if (!Schema.Table("NS_Booking_CartHold").Exists())
        {
            Create.TableFor<BookingCartHold>();
        }
    }
}
