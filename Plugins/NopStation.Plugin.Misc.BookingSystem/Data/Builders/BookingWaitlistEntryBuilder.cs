using FluentMigrator.Builders.Create.Table;
using Nop.Data.Extensions;
using Nop.Data.Mapping.Builders;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Data.Builders;

/// <summary>
/// Maps the waitlist entry entity to the database
/// </summary>
public class BookingWaitlistEntryBuilder : NopEntityBuilder<BookingWaitlistEntry>
{
    /// <summary>
    /// Apply entity configuration
    /// </summary>
    /// <param name="table">Create table expression builder</param>
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table.WithColumn(nameof(BookingWaitlistEntry.BookingProductConfigId)).AsInt32().ForeignKey<BookingProductConfig>();
        table.WithColumn(nameof(BookingWaitlistEntry.CustomerId)).AsInt32().NotNullable();
    }
}
