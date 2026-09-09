using FluentMigrator;
using FluentMigrator.Postgres;

namespace Ofertownia.Applications.Database.Migrations;

[Migration(2026090901)]
public sealed class CreateApplicationsMigration : ForwardOnlyMigration
{
    public override void Up()
    {
        Create.Table("applications")
            .WithColumn("id").AsInt32().NotNullable().PrimaryKey("pk_applications")
                .Identity(PostgresGenerationType.ByDefault)
            .WithColumn("offer_id").AsInt32().NotNullable()
            .WithColumn("employer_id").AsInt32().NotNullable()
            .WithColumn("candidate_id").AsInt32().NotNullable()
            .WithColumn("source").AsString(10).NotNullable()
            .WithColumn("stage").AsString(20).NotNullable()
            .WithColumn("rating").AsInt16().Nullable()
            .WithColumn("cover_letter").AsString(4000).NotNullable()
            .WithColumn("submitted_at").AsDateTimeOffset().NotNullable()
            .WithColumn("viewed_at").AsDateTimeOffset().Nullable()
            .WithColumn("updated_at").AsDateTimeOffset().NotNullable();

        Create.Index("ix_applications_offer_id").OnTable("applications").OnColumn("offer_id").Ascending();
        Create.Index("ix_applications_candidate_id").OnTable("applications").OnColumn("candidate_id").Ascending();

        Execute.Sql("alter table applications alter column id set start with 50001 restart");
    }
}
