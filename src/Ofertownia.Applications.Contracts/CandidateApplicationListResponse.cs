namespace Ofertownia.Applications.Contracts;

public sealed record CandidateApplicationListResponse
{
    public required IReadOnlyList<CandidateApplicationItem> Items { get; init; }
}

public sealed record CandidateApplicationItem
{
    public int Id { get; init; }
    public int OfferId { get; init; }
    public required string Stage { get; init; }
    public DateTimeOffset SubmittedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
