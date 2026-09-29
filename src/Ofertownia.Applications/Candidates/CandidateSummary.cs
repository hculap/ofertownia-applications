namespace Ofertownia.Applications.Candidates;

/// <summary>Candidate summary from the candidates service (<c>/internal/candidates/...</c>).</summary>
public sealed record CandidateSummary
{
    public int Id { get; init; }
    public required string DisplayName { get; init; }
    public string? City { get; init; }
    public bool Anonymized { get; init; }

    /// <summary>Shown when the candidates service does not know the candidate.</summary>
    public static CandidateSummary Unknown(int id) =>
        new() { Id = id, DisplayName = $"Kandydat {id}", City = null, Anonymized = false };
}
