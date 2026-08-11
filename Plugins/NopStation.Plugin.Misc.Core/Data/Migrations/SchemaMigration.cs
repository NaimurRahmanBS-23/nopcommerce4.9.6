using FluentMigrator;
using Nop.Data.Extensions;
using Nop.Data.Migrations;
using NopStation.Plugin.Misc.Core.Domains;
using NopStation.Plugin.Misc.Core.Domains.SMS;
using NopStation.Plugin.Misc.Core.Infrastructure;

namespace NopStation.Plugin.Misc.Core.Data.Migrations;

[NopMigration("2026-02-07 00:00:00", "NopStation.Sms base schema create", MigrationProcessType.NoMatter)]
public class SchemaMigration : AutoReversingMigration
{
    #region Methods

    public override void Up()
    {
        if (!Schema.Table<License>().Exists())
            Create.TableFor<License>();

        if (!Schema.Table<QueuedSms>().Exists())
            Create.TableFor<QueuedSms>();

        if (!Schema.Table<SmsTemplate>().Exists())
            Create.TableFor<SmsTemplate>();
    }

    #endregion
}
