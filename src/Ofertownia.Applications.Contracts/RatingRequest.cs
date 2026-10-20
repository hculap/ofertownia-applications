namespace Ofertownia.Applications.Contracts;

public sealed record RatingRequest
{
    public int? Rating { get; init; }
}
