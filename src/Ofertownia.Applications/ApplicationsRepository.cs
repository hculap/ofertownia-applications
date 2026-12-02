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
    /// Finds an application of <paramref name="employerId"/>; another employer's application is <c>null</c>,
    /// like a missing one.
    /// </summary>
    public async Task<ApplicationRow?> FindForEmployerAsync(int employerId, int id, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<ApplicationRow>(new CommandDefinition(
            $"select {ApplicationColumns} from applications where id = @id and employer_id = @employerId",
            new { id, employerId },
            cancellationToken: cancellationToken));
    }

    /// <summary>Stage history of an application, oldest change first.</summary>
    public async Task<IReadOnlyList<StageChangeRow>> ListStageChangesAsync(
        int applicationId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<StageChangeRow>(new CommandDefinition(
            """
            select from_stage, to_stage, changed_by_user_id, changed_at
            from stage_changes
            where application_id = @applicationId
            order by changed_at, id
            """,
            new { applicationId },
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

    /// <summary>
    /// Sets <c>viewed_at</c> when the application is opened for the first time; later calls keep the first time.
    /// Returns <c>false</c> when the application does not exist or belongs to another employer.
    /// </summary>
    public async Task<bool> MarkViewedAsync(int employerId, int id, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            update applications
            set viewed_at = coalesce(viewed_at, @now),
                updated_at = case when viewed_at is null then @now else updated_at end
            where id = @id and employer_id = @employerId
            """,
            new { id, employerId, now },
            cancellationToken: cancellationToken));
        return updated > 0;
    }

    /// <summary>Returns <c>false</c> when the application does not exist or belongs to another employer.</summary>
    public async Task<bool> RateAsync(
        int employerId, int id, int rating, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var updated = await connection.ExecuteAsync(new CommandDefinition(
            "update applications set rating = @rating, updated_at = @now where id = @id and employer_id = @employerId",
            new { id, employerId, rating = (short)rating, now },
            cancellationToken: cancellationToken));
        return updated > 0;
    }

    /// <summary>
    /// Moves an application of <paramref name="employerId"/> to <paramref name="toStage"/> and records the change
    /// in <c>stage_changes</c>, in one transaction. Returns <c>null</c> when the application does not exist or
    /// belongs to another employer. When the application already is in <paramref name="toStage"/>, nothing is written.
    /// </summary>
    public async Task<StageChange?> ChangeStageAsync(
        int employerId, int id, string toStage, int changedByUserId, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var current = await connection.QuerySingleOrDefaultAsync<ApplicationRow>(new CommandDefinition(
            $"select {ApplicationColumns} from applications where id = @id and employer_id = @employerId for update",
            new { id, employerId },
            transaction,
            cancellationToken: cancellationToken));
        if (current is null)
        {
            return null;
        }

        var changed = current.Stage != toStage;
        var changedAt = now;
        if (changed)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "update applications set stage = @toStage, updated_at = @now where id = @id",
                new { id, toStage, now },
                transaction,
                cancellationToken: cancellationToken));

            // The stored time (microseconds) goes into the event, so it matches the history row exactly.
            var history = await connection.QuerySingleAsync<StageChangeRow>(new CommandDefinition(
                """
                insert into stage_changes (application_id, from_stage, to_stage, changed_by_user_id, changed_at)
                values (@id, @fromStage, @toStage, @changedByUserId, @now)
                returning from_stage, to_stage, changed_by_user_id, changed_at
                """,
                new { id, fromStage = current.Stage, toStage, changedByUserId, now },
                transaction,
                cancellationToken: cancellationToken));
            changedAt = history.ChangedAt;
        }

        await transaction.CommitAsync(cancellationToken);
        return new StageChange(current.Id, current.CandidateId, current.OfferId, current.EmployerId,
            FromStage: current.Stage, ToStage: toStage, Changed: changed, ChangedAt: changedAt);
    }

    /// <summary>
    /// Moves an application to <paramref name="toStage"/> and records the change in <c>stage_changes</c>.
    /// Returns <c>null</c> when the application does not exist.
    /// </summary>
    public async Task<StageChange?> MoveToStageAsync(
        int id, string toStage, int changedByUserId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var current = await connection.QuerySingleOrDefaultAsync<ApplicationRow>(new CommandDefinition(
            $"select {ApplicationColumns} from applications where id = @id",
            new { id },
            cancellationToken: cancellationToken));
        if (current is null)
        {
            return null;
        }

        await connection.ExecuteAsync(new CommandDefinition(
            "update applications set stage = @toStage, updated_at = @now where id = @id",
            new { id, toStage, now },
            cancellationToken: cancellationToken));

        var history = await connection.QuerySingleAsync<StageChangeRow>(new CommandDefinition(
            """
            insert into stage_changes (application_id, from_stage, to_stage, changed_by_user_id, changed_at)
            values (@id, @fromStage, @toStage, @changedByUserId, @now)
            returning from_stage, to_stage, changed_by_user_id, changed_at
            """,
            new { id, fromStage = current.Stage, toStage, changedByUserId, now },
            cancellationToken: cancellationToken));

        return new StageChange(current.Id, current.CandidateId, current.OfferId, current.EmployerId,
            FromStage: current.Stage, ToStage: toStage, Changed: current.Stage != toStage, ChangedAt: history.ChangedAt);
    }
}
