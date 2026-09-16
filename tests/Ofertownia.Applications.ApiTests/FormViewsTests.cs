using System.Net;
using Ofertownia.Applications.ApiTests.Clients;
using Ofertownia.Applications.ApiTests.Infrastructure;
using Ofertownia.Applications.ApiTests.Steps;

namespace Ofertownia.Applications.ApiTests;

public sealed class FormViewsTests : ApiTestBase
{
    [Test]
    public async Task Form_view_is_recorded_with_source_time_and_candidate_from_header()
    {
        var response = await Api.AsCandidate(2005).RecordFormViewAsync(101, "search");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await FormViews.FormViewsOfAsync(101),
            Is.EqualTo(new[]
            {
                new FormViewRow { OfferId = 101, ViewedAt = Time.GetUtcNow(), Source = "search", CandidateId = 2005 },
            }));
    }

    [Test]
    public async Task Form_view_without_candidate_header_is_recorded_without_candidate()
    {
        var response = await Api.WithoutDemoUser().RecordFormViewAsync(101, "direct");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That((await FormViews.FormViewsOfAsync(101)).Single().CandidateId, Is.Null);
    }

    [Test]
    public async Task Form_view_with_non_numeric_candidate_header_is_recorded_without_candidate()
    {
        var response = await Api.WithDemoHeaders((ApplicationsApiClient.CandidateIdHeader, "kandydat"))
            .RecordFormViewAsync(101, "list");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That((await FormViews.FormViewsOfAsync(101)).Single().CandidateId, Is.Null);
    }

    [TestCase("newsletter")]
    [TestCase(null)]
    public async Task Form_view_with_unknown_source_returns_400(string? source)
    {
        var response = await Api.RecordFormViewAsync(101, source);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Nieprawidłowe dane"));
        Assert.That(problem.Errors!["source"],
            Is.EqualTo(new[] { "Nieznane źródło. Dozwolone wartości: list, search, direct." }));
        Assert.That(await FormViews.FormViewsOfAsync(101), Is.Empty);
    }
}
