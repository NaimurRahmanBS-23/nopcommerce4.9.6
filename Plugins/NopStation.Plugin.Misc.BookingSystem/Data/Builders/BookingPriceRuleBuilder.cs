using FluentMigrator.Builders.Create.Table;
using Nop.Data.Extensions;
using Nop.Data.Mapping.Builders;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Data.Builders;

/// <summary>
/// Maps the booking price rule entity to the database
/// </summary>
public class BookingPriceRuleBuilder : NopEntityBuilder<BookingPriceRule>
{
    /// <summary>
    /// Apply entity configuration
    /// </summary>
    /// <param name="table">Create table expression builder</param>
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table.WithColumn(nameof(BookingPriceRule.BookingProductConfigId)).AsInt32().ForeignKey<BookingProductConfig>();
        table.WithColumn(nameof(BookingPriceRule.Name)).AsString(512).NotNullable();
    }
}
