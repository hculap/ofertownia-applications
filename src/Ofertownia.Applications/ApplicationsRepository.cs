using Dapper;
using Npgsql;

namespace Ofertownia.Applications;

public sealed class ApplicationsRepository(NpgsqlDataSource dataSource)
{
    private const string ApplicationColumns =
        """
        id, offer_id, employer_id, candidate_id, source, stage, rating, cover_letter,
        submitted_at, viewed_at, updated_at
        """;

    public async Task<IReadOnlyList<ApplicationRow>> ListForCandidateAsync(
        int candidateId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<ApplicationRow>(new CommandDefinition(
            $"""
            select {ApplicationColumns}
            from applications
            where candidate_id = @candidateId
            order by submitted_at desc, id desc
            """,
            new { candidateId },
            cancellationToken: cancellationToken));
        return rows.AsList();
    }

    /// <summary>Applications of one offer, newest first; <paramref name="stage"/> <c>null</c> means any stage.</summary>
    public async Task<IReadOnlyList<ApplicationRow>> ListForOfferAsync(
        int offerId, string? stage, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<ApplicationRow>(new CommandDefinition(
            $"""
            select {ApplicationColumns}
            from applications
            where offer_id = @offerId and (@stage::text is null or stage = @stage)
            order by submitted_at desc, id desc
            """,
            new { offerId, stage },
            cancellationToken: cancellationToken));
        return rows.AsList();
    }

    /// <summary>
    /// Saves a new application in stage <c>new</c>. <paramref name="employerId"/> is the owner of the offer
    /// at submission time, so later owner checks do not need the offers service.
    /// </summary>
    public async Task<ApplicationRow> InsertAsync(
        int candidateId, int employerId, NewApplication application, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleAsync<ApplicationRow>(new CommandDefinition(
            $"""
            insert into applications (offer_id, employer_id, candidate_id, source, stage, cover_letter,
                                      submitted_at, updated_at)
            values (@OfferId, @employerId, @candidateId, @Source, @stage, @CoverLetter, @now, @now)
            returning {ApplicationColumns}
            """,
            new
            {
                application.OfferId, employerId, candidateId, application.Source, stage = ApplicationStage.New,
                application.CoverLetter, now,
            },
            cancellationToken: cancellationToken));
    }
}
