using System.Net;
using Ofertownia.Applications.ApiTests.Clients;
using Ofertownia.Applications.ApiTests.Infrastructure;
using Ofertownia.Applications.Contracts;

namespace Ofertownia.Applications.ApiTests;

public sealed class ApplicationDetailsTests : ApiTestBase
{
    [Test]
    public async Task Details_return_cover_letter_candidate_summary_and_stage_history_oldest_first()
    {
        var now = Time.GetUtcNow();
        CandidatesApi.GivenCandidate(2003, "Ewa Zielińska", "Poznań");
        var id = await Applications.GivenApplicationAsync(offerId: 105, candidateId: 2003, source: "direct",
            stage: "interview", rating: 5, coverLetter: "Mam pięć lat doświadczenia w obsłudze klienta.",
            submittedAt: now.AddDays(-10), viewedAt: now.AddDays(-9));
        await Applications.GivenStageChangeAsync(id, "in_review", "interview", 12, now.AddDays(-3));
        await Applications.GivenStageChangeAsync(id, "new", "in_review", 11, now.AddDays(-8));

        var response = await Api.GetApplicationAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var details = await response.ReadJsonAsync<ApplicationDetails>();
        Assert.That(details with { StageHistory = [] }, Is.EqualTo(new ApplicationDetails
        {
            Id = id,
            OfferId = 105,
            Candidate = new ApplicationCandidate { Id = 2003, DisplayName = "Ewa Zielińska", City = "Poznań", Anonymized = false },
            CoverLetter = "Mam pięć lat doświadczenia w obsłudze klienta.",
            Source = "direct",
            Stage = "interview",
            Rating = 5,
            SubmittedAt = now.AddDays(-10),
            ViewedAt = now.AddDays(-9),
            StageHistory = [],
        }));
        Assert.That(details.StageHistory, Is.EqualTo(new[]
        {
            new StageHistoryEntry { FromStage = "new", ToStage = "in_review", ChangedByUserId = 11, ChangedAt = now.AddDays(-8) },
            new StageHistoryEntry { FromStage = "in_review", ToStage = "interview", ChangedByUserId = 12, ChangedAt = now.AddDays(-3) },
        }));
    }

    [Test]
    public async Task Details_fetch_one_candidate_summary_and_do_not_call_offers()
    {
        CandidatesApi.GivenCandidate(2001);
        var id = await Applications.GivenApplicationAsync(candidateId: 2001);

        await Api.GetApplicationAsync(id);

        Assert.That(CandidatesApi.RequestCount, Is.EqualTo(1));
        Assert.That(CandidatesApi.SummaryBatches, Is.Empty);
        Assert.That(OffersApi.RequestCount, Is.Zero);
    }

    [Test]
    public async Task Details_show_anonymized_candidate()
    {
        CandidatesApi.GivenAnonymizedCandidate(2004);
        var id = await Applications.GivenApplicationAsync(candidateId: 2004);

        var details = await (await Api.GetApplicationAsync(id)).ReadJsonAsync<ApplicationDetails>();

        Assert.That(details.Candidate.Anonymized, Is.True);
        Assert.That(details.Candidate.DisplayName, Is.EqualTo("Kandydat zanonimizowany"));
        Assert.That(details.Candidate.City, Is.Null);
    }

    [Test]
    public async Task Details_show_placeholder_for_candidate_unknown_to_candidates_service()
    {
        var id = await Applications.GivenApplicationAsync(candidateId: 2150);

        var details = await (await Api.GetApplicationAsync(id)).ReadJsonAsync<ApplicationDetails>();

        Assert.That(details.Candidate, Is.EqualTo(
            new ApplicationCandidate { Id = 2150, DisplayName = "Kandydat 2150", City = null, Anonymized = false }));
    }

    [Test]
    public async Task Details_of_application_of_another_employer_return_404_like_missing_one()
    {
        var id = await Applications.GivenApplicationAsync(offerId: 108, employerId: 2);

        var otherEmployers = await Api.AsEmployer(1, 11).GetApplicationAsync(id);
        var missing = await Api.AsEmployer(1, 11).GetApplicationAsync(99999);

        Assert.That(otherEmployers.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await otherEmployers.ReadProblemAsync()).Detail, Is.EqualTo("Nie znaleziono aplikacji."));
        Assert.That(missing.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await missing.ReadProblemAsync()).Detail, Is.EqualTo("Nie znaleziono aplikacji."));
        Assert.That(CandidatesApi.RequestCount, Is.Zero);
        Assert.That(OffersApi.RequestCount, Is.Zero);
    }

    [Test]
    public async Task Marking_as_viewed_sets_viewed_at_to_now()
    {
        var id = await Applications.GivenApplicationAsync();

        var response = await Api.MarkViewedAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        var stored = await Applications.FindAsync(id);
        Assert.That(stored!.ViewedAt, Is.EqualTo(Time.GetUtcNow()));
        Assert.That(stored.UpdatedAt, Is.EqualTo(Time.GetUtcNow()));
    }

    [Test]
    public async Task Marking_as_viewed_again_keeps_the_first_time()
    {
        var id = await Applications.GivenApplicationAsync();
        await Api.MarkViewedAsync(id);
        var firstViewedAt = Time.GetUtcNow();
        Time.Advance(TimeSpan.FromDays(1));

        var response = await Api.AsEmployer(1, 12).MarkViewedAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        var stored = await Applications.FindAsync(id);
        Assert.That(stored!.ViewedAt, Is.EqualTo(firstViewedAt));
        Assert.That(stored.UpdatedAt, Is.EqualTo(firstViewedAt));
    }

    [Test]
    public async Task Marking_application_of_another_employer_returns_404_and_keeps_it_unviewed()
    {
        var id = await Applications.GivenApplicationAsync(offerId: 108, employerId: 2);

        var response = await Api.AsEmployer(1, 11).MarkViewedAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await Applications.FindAsync(id))!.ViewedAt, Is.Null);
    }

    [Test]
    public async Task Details_without_employer_headers_return_401()
    {
        var id = await Applications.GivenApplicationAsync();

        var response = await Api.WithoutDemoUser().GetApplicationAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }
}
