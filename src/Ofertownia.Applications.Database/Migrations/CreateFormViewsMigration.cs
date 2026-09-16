using FluentMigrator;
using FluentMigrator.Postgres;

namespace Ofertownia.Applications.Database.Migrations;

[Migration(2026091601)]
public sealed class CreateFormViewsMigration : ForwardOnlyMigration
{
    public override void Up()
    {
        Create.Table("form_views")
            .WithColumn("id").AsInt64().NotNullable().PrimaryKey("pk_form_views")
                .Identity(PostgresGenerationType.ByDefault)
            .WithColumn("offer_id").AsInt32().NotNullable()
            .WithColumn("viewed_at").AsDateTimeOffset().NotNullable()
            .WithColumn("source").AsString(10).NotNullable()
            .WithColumn("candidate_id").AsInt32().Nullable();

        Create.Index("ix_form_views_offer_id").OnTable("form_views").OnColumn("offer_id").Ascending();
    }
}
