namespace Ofertownia.Applications.Offers;

/// <summary>The fields of the offers service's <c>GET /internal/offers/{id}</c> response that this service uses.</summary>
public sealed record OfferInfo
{
    public int Id { get; init; }
    public int EmployerId { get; init; }
    public required string Status { get; init; }
    public bool AcceptsApplications { get; init; }
}
