namespace Ofertownia.Events;

public sealed record ApplicationSubmitted
{
    public int ApplicationId { get; init; }
    public int CandidateId { get; init; }
    public int OfferId { get; init; }
    public int EmployerId { get; init; }
    public required string Source { get; init; }
    public DateTimeOffset SubmittedAt { get; init; }
}
