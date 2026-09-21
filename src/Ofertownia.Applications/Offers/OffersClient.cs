using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Ofertownia.Applications.Offers;

/// <summary>Client of the offers service (<c>Services:Offers</c>).</summary>
public sealed class OffersClient(HttpClient http)
{
    /// <summary>Returns the offer in any status, or <c>null</c> when the offers service does not know it.</summary>
    public async Task<OfferInfo?> GetOfferAsync(int offerId, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync($"/internal/offers/{offerId}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OfferInfo>(JsonSerializerOptions.Web, cancellationToken)
            ?? throw new InvalidOperationException($"Offers service returned an empty body for offer {offerId}.");
    }
}
