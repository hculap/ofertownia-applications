using System.Net;
using System.Net.Http.Json;

namespace Ofertownia.Applications.ApiTests.Infrastructure;

/// <summary>The offers service as seen by this service: <c>GET /internal/offers/{id}</c>.</summary>
public sealed class FakeOffersApi(StubHttpHandler http)
{
    public void GivenOffer(int id, int employerId = 1, string status = "published") =>
        http.On(HttpMethod.Get, $"/internal/offers/{id}", _ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new
            {
                id,
                title = "Programista .NET",
                employerId,
                employerName = $"Pracodawca {employerId}",
                employerContactEmail = $"kontakt@pracodawca{employerId}.example.test",
                city = "Warszawa",
                category = "it",
                status,
                publishedAt = (DateTimeOffset?)null,
                expiresAt = (DateTimeOffset?)null,
                acceptsApplications = status == "published",
            }),
        });

    public int RequestCount => http.Requests.Count;
}
