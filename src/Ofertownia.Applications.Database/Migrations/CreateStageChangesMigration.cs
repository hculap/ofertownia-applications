using FluentMigrator;
using FluentMigrator.Postgres;

namespace Ofertownia.Applications.Database.Migrations;

[Migration(2026100601)]
public sealed class CreateStageChangesMigration : ForwardOnlyMigration
{
    public override void Up()
    {
        Create.Table("stage_changes")
            .WithColumn("id").AsInt64().NotNullable().PrimaryKey("pk_stage_changes")
                .Identity(PostgresGenerationType.ByDefault)
            .WithColumn("application_id").AsInt32().NotNullable()
                .ForeignKey("fk_stage_changes_application_id", "applications", "id")
            .WithColumn("from_stage").AsString(20).NotNullable()
            .WithColumn("to_stage").AsString(20).NotNullable()
            .WithColumn("changed_by_user_id").AsInt32().Nullable()
            .WithColumn("changed_at").AsDateTimeOffset().NotNullable();

        Create.Index("ix_stage_changes_application_id").OnTable("stage_changes").OnColumn("application_id").Ascending();
    }
}
