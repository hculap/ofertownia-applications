namespace Ofertownia.Applications.Contracts;

public sealed record NoteRequest
{
    public string? Content { get; init; }
}
