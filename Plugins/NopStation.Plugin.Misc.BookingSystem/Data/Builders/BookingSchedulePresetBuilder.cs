using FluentMigrator.Builders.Create.Table;
using Nop.Data.Mapping.Builders;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Data.Builders;

public class BookingSchedulePresetBuilder : NopEntityBuilder<BookingSchedulePreset>
{
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table.WithColumn(nameof(BookingSchedulePreset.Name)).AsString(400).NotNullable();
    }
}
