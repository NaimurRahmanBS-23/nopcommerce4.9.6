using FluentMigrator.Builders.Create.Table;
using Nop.Data.Mapping.Builders;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Data.Builders;

public class BookingCartHoldBuilder : NopEntityBuilder<BookingCartHold>
{
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table
            .WithColumn(nameof(BookingCartHold.CustomerId)).AsInt32().NotNullable()
            .WithColumn(nameof(BookingCartHold.StoreId)).AsInt32().NotNullable()
            .WithColumn(nameof(BookingCartHold.ProductId)).AsInt32().NotNullable()
            .WithColumn(nameof(BookingCartHold.BookingProductConfigId)).AsInt32().NotNullable()
            .WithColumn(nameof(BookingCartHold.ShoppingCartItemId)).AsInt32().Nullable()
            .WithColumn(nameof(BookingCartHold.StartDateTimeUtc)).AsDateTime2().NotNullable()
            .WithColumn(nameof(BookingCartHold.EndDateTimeUtc)).AsDateTime2().NotNullable()
            .WithColumn(nameof(BookingCartHold.Quantity)).AsInt32().NotNullable()
            .WithColumn(nameof(BookingCartHold.CreatedOnUtc)).AsDateTime2().NotNullable()
            .WithColumn(nameof(BookingCartHold.ExpiresAtUtc)).AsDateTime2().NotNullable();
    }
}
