using FluentMigrator;
using FluentMigrator.Postgres;

namespace Ofertownia.Applications.Database.Migrations;

[Migration(2026120201)]
public sealed class CreateApplicationNotesMigration : ForwardOnlyMigration
{
    public override void Up()
    {
        Create.Table("application_notes")
            .WithColumn("id").AsInt32().NotNullable().PrimaryKey("pk_application_notes")
                .Identity(PostgresGenerationType.ByDefault)
            .WithColumn("application_id").AsInt32().NotNullable()
                .ForeignKey("fk_application_notes_application_id", "applications", "id")
            .WithColumn("author_user_id").AsInt32().NotNullable()
            .WithColumn("content").AsString(1000).NotNullable()
            .WithColumn("created_at").AsDateTimeOffset().NotNullable();

        Create.Index("ix_application_notes_application_id_created_at")
            .OnTable("application_notes")
            .OnColumn("application_id").Ascending()
            .OnColumn("created_at").Ascending();
    }
}
