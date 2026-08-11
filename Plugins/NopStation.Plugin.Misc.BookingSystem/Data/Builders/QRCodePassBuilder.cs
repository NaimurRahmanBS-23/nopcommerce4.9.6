using FluentMigrator.Builders.Create.Table;
using Nop.Data.Extensions;
using Nop.Data.Mapping.Builders;
using NopStation.Plugin.Misc.BookingSystem.Domains;

namespace NopStation.Plugin.Misc.BookingSystem.Data.Builders;

/// <summary>
/// Maps the QR code pass entity to the database
/// </summary>
public class QRCodePassBuilder : NopEntityBuilder<QRCodePass>
{
    /// <summary>
    /// Apply entity configuration
    /// </summary>
    /// <param name="table">Create table expression builder</param>
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table.WithColumn(nameof(QRCodePass.BookingOrderItemDetailsId)).AsInt32().ForeignKey<BookingOrderItemDetails>();
    }
}
