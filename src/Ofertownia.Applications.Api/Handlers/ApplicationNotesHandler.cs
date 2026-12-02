using Ofertownia.Applications.Api.Http;
using Ofertownia.Applications.Contracts;
using Ofertownia.Applications.Notes;

namespace Ofertownia.Applications.Api.Handlers;

public sealed class ApplicationNotesHandler(
    ApplicationsRepository applications,
    ApplicationNotesRepository notes,
    TimeProvider time,
    ILogger<ApplicationNotesHandler> logger)
{
    private const string ApplicationNotFound = "Nie znaleziono aplikacji.";

    public async Task<IResult> AddAsync(
        DemoEmployer employer, int applicationId, NoteRequest request, CancellationToken cancellationToken)
    {
        var content = request.Content?.Trim() ?? string.Empty;
        if (ApplicationNoteContent.Validate(content) is { } error)
        {
            return ApiProblems.Validation(ValidationErrors.For("content", error));
        }

        if (!await applications.ExistsForEmployerAsync(employer.EmployerId, applicationId, cancellationToken))
        {
            return ApiProblems.NotFound(ApplicationNotFound);
        }

        var note = await notes.InsertAsync(applicationId, employer.UserId, content, time.GetUtcNow(), cancellationToken);

        logger.LogInformation(
            "Note {NoteId} added to application {ApplicationId} by employer {EmployerId}, user {UserId}, {ContentLength} characters",
            note.Id, applicationId, employer.EmployerId, employer.UserId, content.Length);
        return TypedResults.Created((string?)null, ToNote(note));
    }

    public async Task<IResult> ListAsync(DemoEmployer employer, int applicationId, CancellationToken cancellationToken)
    {
        if (!await applications.ExistsForEmployerAsync(employer.EmployerId, applicationId, cancellationToken))
        {
            return ApiProblems.NotFound(ApplicationNotFound);
        }

        var rows = await notes.ListForApplicationAsync(applicationId, cancellationToken);
        return TypedResults.Ok(new ApplicationNoteListResponse
        {
            ApplicationId = applicationId,
            Items = rows.Select(ToNote).ToList(),
        });
    }

    private static ApplicationNote ToNote(ApplicationNoteRow row) => new()
    {
        Id = row.Id,
        Content = row.Content,
        AuthorUserId = row.AuthorUserId,
        CreatedAt = row.CreatedAt,
    };
}
