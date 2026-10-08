namespace Ofertownia.Events;

public sealed record ApplicationStageChanged
{
    public int ApplicationId { get; init; }
    public int CandidateId { get; init; }
    public int OfferId { get; init; }
    public int EmployerId { get; init; }
    public required string FromStage { get; init; }
    public required string ToStage { get; init; }
    public DateTimeOffset ChangedAt { get; init; }
}
