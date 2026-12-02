namespace Ofertownia.Applications.Contracts;

public sealed record BulkStageRequest
{
    public IReadOnlyList<int>? ApplicationIds { get; init; }
    public string? Stage { get; init; }
}
