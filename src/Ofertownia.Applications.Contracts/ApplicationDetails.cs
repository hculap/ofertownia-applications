namespace Ofertownia.Applications.Contracts;

public sealed record ApplicationDetails
{
    public int Id { get; init; }
    public int OfferId { get; init; }
    public required ApplicationCandidate Candidate { get; init; }
    public required string CoverLetter { get; init; }
    public required string Source { get; init; }
    public required string Stage { get; init; }
    public int? Rating { get; init; }
    public DateTimeOffset SubmittedAt { get; init; }
    public DateTimeOffset? ViewedAt { get; init; }
    public required IReadOnlyList<StageHistoryEntry> StageHistory { get; init; }
}

public sealed record StageHistoryEntry
{
    public required string FromStage { get; init; }
    public required string ToStage { get; init; }
    public int? ChangedByUserId { get; init; }
    public DateTimeOffset ChangedAt { get; init; }
}
