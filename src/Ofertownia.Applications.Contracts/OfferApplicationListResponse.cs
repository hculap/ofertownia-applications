namespace Ofertownia.Applications.Contracts;

public sealed record OfferApplicationListResponse
{
    public int OfferId { get; init; }
    public required IReadOnlyList<OfferApplicationItem> Items { get; init; }
}

public sealed record OfferApplicationItem
{
    public int Id { get; init; }
    public required ApplicationCandidate Candidate { get; init; }
    public DateTimeOffset SubmittedAt { get; init; }
    public required string Source { get; init; }
    public required string Stage { get; init; }
    public int? Rating { get; init; }
    public bool Viewed { get; init; }
}
