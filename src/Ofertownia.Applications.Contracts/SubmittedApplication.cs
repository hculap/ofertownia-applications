namespace Ofertownia.Applications.Contracts;

public sealed record SubmittedApplication
{
    public int Id { get; init; }
    public int OfferId { get; init; }
    public required string Stage { get; init; }
    public DateTimeOffset SubmittedAt { get; init; }
}
