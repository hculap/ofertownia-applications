namespace Ofertownia.Applications.Contracts;

/// <summary>Candidate summary shown with an application.</summary>
public sealed record ApplicationCandidate
{
    public int Id { get; init; }
    public required string DisplayName { get; init; }
    public string? City { get; init; }
    public bool Anonymized { get; init; }
}
