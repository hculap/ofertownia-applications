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
