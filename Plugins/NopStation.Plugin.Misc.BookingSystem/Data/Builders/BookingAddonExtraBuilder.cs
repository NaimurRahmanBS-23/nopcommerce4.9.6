using FluentMigrator.Builders.Create.Table;
using Nop.Data.Extensions;
using Nop.Data.Mapping.Builders;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Data.Builders;

/// <summary>
/// Maps the booking add-on extra entity to the database
/// </summary>
public class BookingAddonExtraBuilder : NopEntityBuilder<BookingAddonExtra>
{
    /// <summary>
    /// Apply entity configuration
    /// </summary>
    /// <param name="table">Create table expression builder</param>
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table.WithColumn(nameof(BookingAddonExtra.BookingProductConfigId)).AsInt32().ForeignKey<BookingProductConfig>();
        table.WithColumn(nameof(BookingAddonExtra.Name)).AsString(200).NotNullable();
        table.WithColumn(nameof(BookingAddonExtra.Price)).AsDecimal(18, 4).NotNullable();
        table.WithColumn(nameof(BookingAddonExtra.BillingTypeId)).AsInt32().NotNullable();
        table.WithColumn(nameof(BookingAddonExtra.IsRequired)).AsBoolean().NotNullable();
        table.WithColumn(nameof(BookingAddonExtra.DisplayOrder)).AsInt32().NotNullable();
    }
}
