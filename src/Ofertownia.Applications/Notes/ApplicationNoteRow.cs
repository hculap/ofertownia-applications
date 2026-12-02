namespace Ofertownia.Applications.Notes;

public sealed record ApplicationNoteRow
{
    public int Id { get; init; }
    public int ApplicationId { get; init; }
    public int AuthorUserId { get; init; }
    public required string Content { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
