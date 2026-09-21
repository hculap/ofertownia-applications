using Dapper;
using Npgsql;

namespace Ofertownia.Applications.ApiTests.Steps;

public sealed record StoredApplication
{
    public int Id { get; init; }
    public int OfferId { get; init; }
    public int EmployerId { get; init; }
    public int CandidateId { get; init; }
    public required string Source { get; init; }
    public required string Stage { get; init; }
    public short? Rating { get; init; }
    public required string CoverLetter { get; init; }
    public DateTimeOffset SubmittedAt { get; init; }
    public DateTimeOffset? ViewedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public sealed class ApplicationSteps(NpgsqlDataSource database, TimeProvider time)
{
    /// <summary>
    /// Inserts an application directly into the database. By default it was submitted a day ago
    /// (fake time) and nobody has opened it yet.
    /// </summary>
    public async Task<int> GivenApplicationAsync(
        int offerId = 101,
        int employerId = 1,
        int candidateId = 2001,
        string source = "list",
        string stage = "new",
        short? rating = null,
        string coverLetter = "Dzień dobry, przesyłam zgłoszenie.",
        DateTimeOffset? submittedAt = null,
        DateTimeOffset? viewedAt = null)
    {
        submittedAt ??= time.GetUtcNow().AddDays(-1);

        await using var connection = await database.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<int>(
            """
            insert into applications (offer_id, employer_id, candidate_id, source, stage, rating, cover_letter,
                                      submitted_at, viewed_at, updated_at)
            values (@offerId, @employerId, @candidateId, @source, @stage, @rating, @coverLetter,
                    @submittedAt, @viewedAt, coalesce(@viewedAt, @submittedAt))
            returning id
            """,
            new { offerId, employerId, candidateId, source, stage, rating, coverLetter, submittedAt, viewedAt });
    }

    public async Task<StoredApplication?> FindAsync(int id)
    {
        await using var connection = await database.OpenConnectionAsync();
        return await connection.QuerySingleOrDefaultAsync<StoredApplication>(
            """
            select id, offer_id, employer_id, candidate_id, source, stage, rating, cover_letter,
                   submitted_at, viewed_at, updated_at
            from applications
            where id = @id
            """,
            new { id });
    }
}
