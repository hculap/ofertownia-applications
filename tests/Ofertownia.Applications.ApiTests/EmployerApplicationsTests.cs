using System.Net;
using Ofertownia.Applications.ApiTests.Clients;
using Ofertownia.Applications.ApiTests.Infrastructure;
using Ofertownia.Applications.Contracts;

namespace Ofertownia.Applications.ApiTests;

public sealed class EmployerApplicationsTests : ApiTestBase
{
    [Test]
    public async Task List_returns_applications_of_offer_newest_first_with_candidate_summaries()
    {
        var now = Time.GetUtcNow();
        OffersApi.GivenOffer(101, employerId: 1);
        CandidatesApi.GivenCandidate(2001, "Anna Kowalska", "Kraków");
        CandidatesApi.GivenCandidate(2002, "Piotr Nowak", "Gdańsk");
        var older = await Applications.GivenApplicationAsync(candidateId: 2001, source: "search", stage: "interview",
            rating: 4, submittedAt: now.AddDays(-5), viewedAt: now.AddDays(-4));
        var newer = await Applications.GivenApplicationAsync(candidateId: 2002, source: "direct",
            submittedAt: now.AddHours(-3));
        await Applications.GivenApplicationAsync(offerId: 102, candidateId: 2001);

        var response = await Api.ListOfferApplicationsAsync(101);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var list = await response.ReadJsonAsync<OfferApplicationListResponse>();
        Assert.That(list.OfferId, Is.EqualTo(101));
        Assert.That(list.Items, Is.EqualTo(new[]
        {
            new OfferApplicationItem
            {
                Id = newer,
                Candidate = new ApplicationCandidate { Id = 2002, DisplayName = "Piotr Nowak", City = "Gdańsk", Anonymized = false },
                SubmittedAt = now.AddHours(-3),
                Source = "direct",
                Stage = "new",
                Rating = null,
                Viewed = false,
            },
            new OfferApplicationItem
            {
                Id = older,
                Candidate = new ApplicationCandidate { Id = 2001, DisplayName = "Anna Kowalska", City = "Kraków", Anonymized = false },
                SubmittedAt = now.AddDays(-5),
                Source = "search",
                Stage = "interview",
                Rating = 4,
                Viewed = true,
            },
        }));
    }

    [Test]
    public async Task List_fetches_candidate_summaries_in_one_call_with_distinct_ids()
    {
        OffersApi.GivenOffer(101);
        CandidatesApi.GivenCandidate(2001);
        CandidatesApi.GivenCandidate(2002);
        await Applications.GivenApplicationAsync(candidateId: 2001);
        await Applications.GivenApplicationAsync(candidateId: 2002);
        await Applications.GivenApplicationAsync(candidateId: 2001);

        var list = await (await Api.ListOfferApplicationsAsync(101)).ReadJsonAsync<OfferApplicationListResponse>();

        Assert.That(list.Items, Has.Count.EqualTo(3));
        Assert.That(CandidatesApi.RequestCount, Is.EqualTo(1));
        Assert.That(CandidatesApi.SummaryBatches.Single(), Is.EquivalentTo(new[] { 2001, 2002 }));
    }

    [Test]
    public async Task List_fetches_candidate_summaries_in_batches_of_at_most_500_ids()
    {
        OffersApi.GivenOffer(101);
        var candidateIds = Enumerable.Range(2001, 501).ToArray();
        foreach (var candidateId in candidateIds)
        {
            CandidatesApi.GivenCandidate(candidateId);
            await Applications.GivenApplicationAsync(candidateId: candidateId);
        }

        var response = await Api.ListOfferApplicationsAsync(101);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var list = await response.ReadJsonAsync<OfferApplicationListResponse>();
        Assert.That(list.Items.Select(item => item.Candidate.Id), Is.EquivalentTo(candidateIds));
        Assert.That(list.Items.Select(item => item.Candidate.DisplayName), Has.All.EqualTo("Anna Kowalska"));
        Assert.That(CandidatesApi.SummaryBatches.Select(batch => batch.Length), Is.EqualTo(new[] { 500, 1 }));
        Assert.That(CandidatesApi.SummaryBatches.SelectMany(batch => batch), Is.EquivalentTo(candidateIds));
    }

    [Test]
    public async Task List_shows_anonymized_candidate_as_returned_by_candidates_service()
    {
        OffersApi.GivenOffer(101);
        CandidatesApi.GivenAnonymizedCandidate(2004);
        await Applications.GivenApplicationAsync(candidateId: 2004);

        var list = await (await Api.ListOfferApplicationsAsync(101)).ReadJsonAsync<OfferApplicationListResponse>();

        Assert.That(list.Items.Single().Candidate, Is.EqualTo(
            new ApplicationCandidate { Id = 2004, DisplayName = "Kandydat zanonimizowany", City = null, Anonymized = true }));
    }

    [Test]
    public async Task List_shows_placeholder_for_candidate_unknown_to_candidates_service()
    {
        OffersApi.GivenOffer(101);
        await Applications.GivenApplicationAsync(candidateId: 2150);

        var list = await (await Api.ListOfferApplicationsAsync(101)).ReadJsonAsync<OfferApplicationListResponse>();

        Assert.That(list.Items.Single().Candidate, Is.EqualTo(
            new ApplicationCandidate { Id = 2150, DisplayName = "Kandydat 2150", City = null, Anonymized = false }));
    }

    [Test]
    public async Task List_of_offer_without_applications_is_empty_and_does_not_call_candidates()
    {
        OffersApi.GivenOffer(101);

        var list = await (await Api.ListOfferApplicationsAsync(101)).ReadJsonAsync<OfferApplicationListResponse>();

        Assert.That(list.Items, Is.Empty);
        Assert.That(CandidatesApi.RequestCount, Is.Zero);
    }

    [Test]
    public async Task List_filters_by_stage()
    {
        OffersApi.GivenOffer(101);
        CandidatesApi.GivenCandidate(2001);
        await Applications.GivenApplicationAsync(stage: "new");
        var rejected = await Applications.GivenApplicationAsync(stage: "rejected");
        await Applications.GivenApplicationAsync(stage: "interview");

        var list = await (await Api.ListOfferApplicationsAsync(101, "rejected")).ReadJsonAsync<OfferApplicationListResponse>();

        Assert.That(list.Items.Select(item => item.Id), Is.EqualTo(new[] { rejected }));
    }

    [Test]
    public async Task List_ignores_empty_stage_filter()
    {
        OffersApi.GivenOffer(101);
        await Applications.GivenApplicationAsync(stage: "new");
        await Applications.GivenApplicationAsync(stage: "hired");

        var list = await (await Api.ListOfferApplicationsAsync(101, "")).ReadJsonAsync<OfferApplicationListResponse>();

        Assert.That(list.Items, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task List_returns_400_for_unknown_stage()
    {
        OffersApi.GivenOffer(101);

        var response = await Api.ListOfferApplicationsAsync(101, "archived");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Errors!["stage"], Is.EqualTo(new[]
        {
            "Nieznany etap. Dozwolone wartości: new, in_review, interview, offer, hired, rejected.",
        }));
    }

    [Test]
    public async Task List_returns_404_for_offer_of_another_employer()
    {
        OffersApi.GivenOffer(108, employerId: 2);
        await Applications.GivenApplicationAsync(offerId: 108, employerId: 2);

        var response = await Api.AsEmployer(1, 11).ListOfferApplicationsAsync(108);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Nie znaleziono"));
        Assert.That(problem.Detail, Is.EqualTo("Nie znaleziono ogłoszenia."));
        Assert.That(CandidatesApi.RequestCount, Is.Zero);
    }

    [Test]
    public async Task List_returns_404_for_missing_offer()
    {
        var response = await Api.ListOfferApplicationsAsync(999);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Detail, Is.EqualTo("Nie znaleziono ogłoszenia."));
    }

    [Test]
    public async Task List_without_employer_headers_returns_401()
    {
        var response = await Api.AsCandidate(2001).ListOfferApplicationsAsync(101);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Brak użytkownika demo"));
    }
}
