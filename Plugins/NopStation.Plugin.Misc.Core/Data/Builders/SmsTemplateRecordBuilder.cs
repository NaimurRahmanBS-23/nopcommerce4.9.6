using FluentMigrator.Builders.Create.Table;
using Nop.Data.Mapping.Builders;
using NopStation.Plugin.Misc.Core.Domains.SMS;

namespace NopStation.Plugin.Misc.Core.Data.Builders;

public class SmsTemplateRecordBuilder : NopEntityBuilder<SmsTemplate>
{
    #region Methods

    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table
            .WithColumn(nameof(SmsTemplate.Name)).AsString(200).NotNullable()
            .WithColumn(nameof(SmsTemplate.Body)).AsString(int.MaxValue).NotNullable()
            .WithColumn(nameof(SmsTemplate.Active)).AsBoolean().NotNullable()
            .WithColumn(nameof(SmsTemplate.LimitedToStores)).AsBoolean().NotNullable()
            .WithColumn(nameof(SmsTemplate.SubjectToAcl)).AsBoolean().NotNullable()
            .WithColumn(nameof(SmsTemplate.ProviderSystemName)).AsString(100).Nullable();
    }

    #endregion
}
