using System.Globalization;
using System.Net.Http.Json;
using Microsoft.AspNetCore.WebUtilities;
using Ofertownia.Applications.Contracts;

namespace Ofertownia.Applications.ApiTests.Clients;

/// <summary>
/// Typed wrapper over the service HTTP API. By default sends the demo headers of candidate 2001
/// and of employer 1, user 11, so both candidate and employer endpoints can be called.
/// </summary>
public sealed class ApplicationsApiClient
{
    public const int DefaultCandidateId = 2001;
    public const int DefaultEmployerId = 1;
    public const int DefaultUserId = 11;

    public const string CandidateIdHeader = "X-Demo-Candidate-Id";
    public const string EmployerIdHeader = "X-Demo-Employer-Id";
    public const string UserIdHeader = "X-Demo-User-Id";

    private readonly HttpClient _http;
    private readonly IReadOnlyDictionary<string, string> _demoHeaders;

    public ApplicationsApiClient(HttpClient http)
        : this(http, new Dictionary<string, string>
        {
            [CandidateIdHeader] = Format(DefaultCandidateId),
            [EmployerIdHeader] = Format(DefaultEmployerId),
            [UserIdHeader] = Format(DefaultUserId),
        })
    {
    }

    private ApplicationsApiClient(HttpClient http, IReadOnlyDictionary<string, string> demoHeaders)
    {
        _http = http;
        _demoHeaders = demoHeaders;
    }

    public ApplicationsApiClient AsCandidate(int candidateId) =>
        new(_http, new Dictionary<string, string> { [CandidateIdHeader] = Format(candidateId) });

    public ApplicationsApiClient AsEmployer(int employerId, int userId) =>
        new(_http, new Dictionary<string, string>
        {
            [EmployerIdHeader] = Format(employerId),
            [UserIdHeader] = Format(userId),
        });

    public ApplicationsApiClient WithDemoHeaders(params (string Name, string Value)[] headers) =>
        new(_http, headers.ToDictionary(header => header.Name, header => header.Value));

    public ApplicationsApiClient WithoutDemoUser() => new(_http, new Dictionary<string, string>());

    public Task<HttpResponseMessage> GetAsync(string uri) => SendAsync(HttpMethod.Get, uri);

    public Task<HttpResponseMessage> GetHealthAsync() => SendAsync(HttpMethod.Get, "/health");

    public Task<HttpResponseMessage> RecordFormViewAsync(int offerId, string? source) =>
        SendAsync(HttpMethod.Post, $"/offers/{offerId}/form-views", new FormViewRequest { Source = source });

    public Task<HttpResponseMessage> SubmitApplicationAsync(ApplicationRequest request) =>
        SendAsync(HttpMethod.Post, "/applications", request);

    public Task<HttpResponseMessage> ListCandidateApplicationsAsync() =>
        SendAsync(HttpMethod.Get, "/candidate/applications");

    public Task<HttpResponseMessage> ListOfferApplicationsAsync(int offerId, string? stage = null) =>
        SendAsync(HttpMethod.Get,
            QueryHelpers.AddQueryString($"/employer/offers/{offerId}/applications", Query(("stage", stage))));

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string uri, object? body = null)
    {
        var request = new HttpRequestMessage(method, uri);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        foreach (var (name, value) in _demoHeaders)
        {
            request.Headers.Add(name, value);
        }

        return _http.SendAsync(request);
    }

    public Task<HttpResponseMessage> GetApplicationAsync(int id) => SendAsync(HttpMethod.Get, $"/employer/applications/{id}");

    public Task<HttpResponseMessage> MarkViewedAsync(int id) =>
        SendAsync(HttpMethod.Post, $"/employer/applications/{id}/viewed");

    public Task<HttpResponseMessage> ChangeStageAsync(int id, string? stage) =>
        SendAsync(HttpMethod.Put, $"/employer/applications/{id}/stage", new StageRequest { Stage = stage });

    public Task<HttpResponseMessage> RateAsync(int id, int? rating) =>
        SendAsync(HttpMethod.Put, $"/employer/applications/{id}/rating", new RatingRequest { Rating = rating });

    public Task<HttpResponseMessage> AddNoteAsync(int id, string? content) =>
        SendAsync(HttpMethod.Post, $"/employer/applications/{id}/notes", new NoteRequest { Content = content });

    public Task<HttpResponseMessage> ListNotesAsync(int id) => SendAsync(HttpMethod.Get, $"/employer/applications/{id}/notes");

    private static Dictionary<string, string?> Query(params (string Name, string? Value)[] parameters) =>
        parameters.Where(p => p.Value is not null).ToDictionary(p => p.Name, p => p.Value);

    private static string Format(int id) => id.ToString(CultureInfo.InvariantCulture);
}
