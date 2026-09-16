using Dapper;
using Npgsql;

namespace Ofertownia.Applications.FormViews;

public sealed class FormViewsRepository(NpgsqlDataSource dataSource)
{
    public async Task InsertAsync(
        int offerId, DateTimeOffset viewedAt, string source, int? candidateId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            """
            insert into form_views (offer_id, viewed_at, source, candidate_id)
            values (@offerId, @viewedAt, @source, @candidateId)
            """,
            new { offerId, viewedAt, source, candidateId },
            cancellationToken: cancellationToken));
    }
}
