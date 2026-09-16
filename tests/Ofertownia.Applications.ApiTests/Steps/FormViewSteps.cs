using Dapper;
using Npgsql;

namespace Ofertownia.Applications.ApiTests.Steps;

public sealed record FormViewRow
{
    public int OfferId { get; init; }
    public DateTimeOffset ViewedAt { get; init; }
    public required string Source { get; init; }
    public int? CandidateId { get; init; }
}

public sealed class FormViewSteps(NpgsqlDataSource database)
{
    public async Task<IReadOnlyList<FormViewRow>> FormViewsOfAsync(int offerId)
    {
        await using var connection = await database.OpenConnectionAsync();
        var rows = await connection.QueryAsync<FormViewRow>(
            """
            select offer_id, viewed_at, source, candidate_id
            from form_views
            where offer_id = @offerId
            order by viewed_at, id
            """,
            new { offerId });
        return rows.AsList();
    }
}
