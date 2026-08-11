using FluentMigrator.Builders.Create.Table;
using Nop.Data.Extensions;
using Nop.Data.Mapping.Builders;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Data.Builders;

/// <summary>
/// Maps the booking resource mapping entity to the database
/// </summary>
public class BookingResourceMappingBuilder : NopEntityBuilder<BookingResourceMapping>
{
    /// <summary>
    /// Apply entity configuration
    /// </summary>
    /// <param name="table">Create table expression builder</param>
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table.WithColumn(nameof(BookingResourceMapping.BookingProductConfigId)).AsInt32().ForeignKey<BookingProductConfig>();
        table.WithColumn(nameof(BookingResourceMapping.ResourceId)).AsInt32().ForeignKey<BookingResource>();
    }
}
