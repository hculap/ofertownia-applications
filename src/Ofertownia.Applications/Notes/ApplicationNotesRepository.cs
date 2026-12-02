using Dapper;
using Npgsql;

namespace Ofertownia.Applications.Notes;

public sealed class ApplicationNotesRepository(NpgsqlDataSource dataSource)
{
    private const string NoteColumns = "id, application_id, author_user_id, content, created_at";

    public async Task<ApplicationNoteRow> InsertAsync(
        int applicationId, int authorUserId, string content, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleAsync<ApplicationNoteRow>(new CommandDefinition(
            $"""
            insert into application_notes (application_id, author_user_id, content, created_at)
            values (@applicationId, @authorUserId, @content, @now)
            returning {NoteColumns}
            """,
            new { applicationId, authorUserId, content, now },
            cancellationToken: cancellationToken));
    }

    /// <summary>Notes of an application, newest first.</summary>
    public async Task<IReadOnlyList<ApplicationNoteRow>> ListForApplicationAsync(
        int applicationId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<ApplicationNoteRow>(new CommandDefinition(
            $"""
            select {NoteColumns}
            from application_notes
            where application_id = @applicationId
            order by created_at desc, id desc
            """,
            new { applicationId },
            cancellationToken: cancellationToken));
        return rows.AsList();
    }
}
