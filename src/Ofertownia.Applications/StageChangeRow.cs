namespace Ofertownia.Applications;

public sealed record StageChangeRow
{
    public required string FromStage { get; init; }
    public required string ToStage { get; init; }
    public int? ChangedByUserId { get; init; }
    public DateTimeOffset ChangedAt { get; init; }
}
