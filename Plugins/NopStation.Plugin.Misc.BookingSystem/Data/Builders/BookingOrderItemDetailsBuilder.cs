using FluentMigrator.Builders.Create.Table;
using Nop.Core.Domain.Orders;
using Nop.Data.Extensions;
using Nop.Data.Mapping.Builders;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Data.Builders;

/// <summary>
/// Maps the booking order item details entity to the database
/// </summary>
public class BookingOrderItemDetailsBuilder : NopEntityBuilder<BookingOrderItemDetails>
{
    /// <summary>
    /// Apply entity configuration
    /// </summary>
    /// <param name="table">Create table expression builder</param>
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table.WithColumn(nameof(BookingOrderItemDetails.OrderItemId)).AsInt32().ForeignKey<OrderItem>();
        table.WithColumn(nameof(BookingOrderItemDetails.BookingProductConfigId)).AsInt32().NotNullable();
    }
}
