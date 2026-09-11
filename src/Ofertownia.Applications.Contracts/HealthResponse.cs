namespace Ofertownia.Applications.Contracts;

public sealed record HealthResponse
{
    public required string Status { get; init; }
}
