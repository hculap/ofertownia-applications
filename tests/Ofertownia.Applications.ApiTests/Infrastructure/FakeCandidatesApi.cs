using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Ofertownia.Applications.ApiTests.Infrastructure;

/// <summary>
/// The candidates service as seen by this service: candidate summaries, one by one
/// (<c>GET /internal/candidates/{id}/summary</c>) and in batches (<c>POST /internal/candidates/summaries</c>).
/// </summary>
public sealed class FakeCandidatesApi
{
    /// <summary>Like the candidates service: more ids in one batch call give 400.</summary>
    private const int MaxIdsPerBatch = 500;

    private readonly StubHttpHandler _http;
    private readonly Dictionary<int, CandidateSummaryBody> _candidates = new();

    public FakeCandidatesApi(StubHttpHandler http)
    {
        _http = http;
        http.On(HttpMethod.Post, "/internal/candidates/summaries", request =>
        {
            var body = JsonSerializer.Deserialize<SummariesRequestBody>(request.Content!.ReadAsStream(), JsonSerializerOptions.Web)!;
            SummaryBatches.Add(body.Ids);
            return body.Ids.Length > MaxIdsPerBatch
                ? new HttpResponseMessage(HttpStatusCode.BadRequest)
                : Json(new { items = body.Ids.Where(_candidates.ContainsKey).Select(id => _candidates[id]) });
        });
    }

    /// <summary>Candidate ids sent in each batch call, in call order.</summary>
    public List<int[]> SummaryBatches { get; } = [];

    public int RequestCount => _http.Requests.Count;

    public void GivenCandidate(int id, string displayName = "Anna Kowalska", string? city = "Kraków") =>
        Add(new CandidateSummaryBody(id, displayName, city, Anonymized: false));

    public void GivenAnonymizedCandidate(int id) =>
        Add(new CandidateSummaryBody(id, "Kandydat zanonimizowany", City: null, Anonymized: true));

    private void Add(CandidateSummaryBody summary)
    {
        _candidates[summary.Id] = summary;
        _http.On(HttpMethod.Get, $"/internal/candidates/{summary.Id}/summary", _ => Json(summary));
    }

    private static HttpResponseMessage Json(object body) =>
        new(HttpStatusCode.OK) { Content = JsonContent.Create(body, options: JsonSerializerOptions.Web) };

    private sealed record SummariesRequestBody(int[] Ids);

    private sealed record CandidateSummaryBody(int Id, string DisplayName, string? City, bool Anonymized);
}
