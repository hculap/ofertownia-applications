namespace Ofertownia.Applications.Contracts;

public sealed record StageChangeResponse
{
    public int Id { get; init; }
    public required string Stage { get; init; }

    /// <summary><c>false</c> when the application already was in the requested stage.</summary>
    public bool Changed { get; init; }
}
