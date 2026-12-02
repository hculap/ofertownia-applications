namespace Ofertownia.Applications.Contracts;

public sealed record BulkStageChangeResponse
{
    public int OfferId { get; init; }
    public required string Stage { get; init; }

    /// <summary>Applications moved to <see cref="Stage"/>.</summary>
    public int Changed { get; init; }

    /// <summary>Applications that already were in <see cref="Stage"/>.</summary>
    public int Skipped { get; init; }
}
