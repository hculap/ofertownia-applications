namespace Ofertownia.Applications.Contracts;

public sealed record RatingResponse
{
    public int Id { get; init; }
    public int Rating { get; init; }
}
