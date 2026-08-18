using FluentMigrator.Builders.Create.Table;
using Nop.Data.Mapping.Builders;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Data.Builders;

public class BookingScheduleHourBuilder : NopEntityBuilder<BookingScheduleHour>
{
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table.WithColumn(nameof(BookingScheduleHour.OwnerTypeId)).AsInt32().NotNullable()
            .WithColumn(nameof(BookingScheduleHour.OwnerId)).AsInt32().NotNullable();
    }
}
