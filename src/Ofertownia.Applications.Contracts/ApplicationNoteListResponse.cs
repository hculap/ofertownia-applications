namespace Ofertownia.Applications.Contracts;

public sealed record ApplicationNoteListResponse
{
    public int ApplicationId { get; init; }
    public required IReadOnlyList<ApplicationNote> Items { get; init; }
}

public sealed record ApplicationNote
{
    public int Id { get; init; }
    public required string Content { get; init; }
    public int AuthorUserId { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}
