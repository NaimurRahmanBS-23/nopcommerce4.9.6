using FluentMigrator.Builders.Create.Table;
using Nop.Data.Mapping.Builders;
using NopStation.Plugin.Misc.Core.Domains.SMS;

namespace NopStation.Plugin.Misc.Core.Data.Builders;

public class QueuedSmsRecordBuilder : NopEntityBuilder<QueuedSms>
{
    #region Methods

    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table
            .WithColumn(nameof(QueuedSms.CustomerId)).AsInt32().Nullable()
            .WithColumn(nameof(QueuedSms.StoreId)).AsInt32().NotNullable()
            .WithColumn(nameof(QueuedSms.Body)).AsString(int.MaxValue).NotNullable()
            .WithColumn(nameof(QueuedSms.PhoneNumber)).AsString(50).NotNullable()
            .WithColumn(nameof(QueuedSms.SentTries)).AsInt32().NotNullable()
            .WithColumn(nameof(QueuedSms.Error)).AsString(int.MaxValue).Nullable()
            .WithColumn(nameof(QueuedSms.CreatedOnUtc)).AsDateTime().NotNullable()
            .WithColumn(nameof(QueuedSms.SentOnUtc)).AsDateTime().Nullable()
            .WithColumn(nameof(QueuedSms.ProviderSystemName)).AsString(100).Nullable()
            .WithColumn(nameof(QueuedSms.ExternalMessageId)).AsString(255).Nullable();
    }

    #endregion
}
