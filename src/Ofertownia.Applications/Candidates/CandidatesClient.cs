using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Ofertownia.Applications.Candidates;

/// <summary>Client of the candidates service (<c>Services:Candidates</c>).</summary>
public sealed class CandidatesClient(HttpClient http)
{
    /// <summary>Summary of one candidate, or <c>null</c> when the candidates service does not know the candidate.</summary>
    public async Task<CandidateSummary?> GetSummaryAsync(int candidateId, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync($"/internal/candidates/{candidateId}/summary", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CandidateSummary>(JsonSerializerOptions.Web, cancellationToken)
            ?? throw new InvalidOperationException($"Candidates service returned an empty body for candidate {candidateId}.");
    }

    /// <summary>
    /// Summaries of many candidates in one call, by candidate id. Candidates that the candidates service
    /// does not know are missing from the result.
    /// </summary>
    public async Task<IReadOnlyDictionary<int, CandidateSummary>> GetSummariesAsync(
        IReadOnlyCollection<int> candidateIds, CancellationToken cancellationToken)
    {
        if (candidateIds.Count == 0)
        {
            return new Dictionary<int, CandidateSummary>();
        }

        using var response = await http.PostAsJsonAsync("/internal/candidates/summaries",
            new SummariesRequest(candidateIds), JsonSerializerOptions.Web, cancellationToken);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<SummariesResponse>(JsonSerializerOptions.Web, cancellationToken)
            ?? throw new InvalidOperationException("Candidates service returned an empty body for candidate summaries.");
        return body.Items.ToDictionary(summary => summary.Id);
    }

    private sealed record SummariesRequest(IReadOnlyCollection<int> Ids);

    private sealed record SummariesResponse(IReadOnlyList<CandidateSummary> Items);
}
