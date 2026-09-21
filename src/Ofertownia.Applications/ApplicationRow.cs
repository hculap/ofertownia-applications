namespace Ofertownia.Applications;

public sealed record ApplicationRow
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
