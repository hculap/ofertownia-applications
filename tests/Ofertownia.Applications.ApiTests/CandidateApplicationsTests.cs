using System.Net;
using Ofertownia.Applications.ApiTests.Clients;
using Ofertownia.Applications.ApiTests.Infrastructure;
using Ofertownia.Applications.ApiTests.Steps;
using Ofertownia.Applications.Contracts;
using Ofertownia.Events;

namespace Ofertownia.Applications.ApiTests;

public sealed class CandidateApplicationsTests : ApiTestBase
{
    [Test]
    public async Task Submit_returns_201_and_saves_application_in_stage_new_with_employer_of_offer()
    {
        OffersApi.GivenOffer(101, employerId: 3);

        var response = await Api.AsCandidate(2005).SubmitApplicationAsync(ValidRequest());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(response.Headers.Location, Is.Null);
        var submitted = await response.ReadJsonAsync<SubmittedApplication>();
        Assert.That(submitted, Is.EqualTo(new SubmittedApplication
        {
            Id = 50001,
            OfferId = 101,
            Stage = "new",
            SubmittedAt = Time.GetUtcNow(),
        }));
        Assert.That(await Applications.FindAsync(submitted.Id), Is.EqualTo(new StoredApplication
        {
            Id = 50001,
            OfferId = 101,
            EmployerId = 3,
            CandidateId = 2005,
            Source = "search",
            Stage = "new",
            Rating = null,
            CoverLetter = "Chętnie dołączę do zespołu.",
            SubmittedAt = Time.GetUtcNow(),
            ViewedAt = null,
            UpdatedAt = Time.GetUtcNow(),
        }));
    }

    [Test]
    public async Task Submit_publishes_ApplicationSubmitted_with_employer_of_offer()
    {
        OffersApi.GivenOffer(101, employerId: 3);

        await Api.AsCandidate(2005).SubmitApplicationAsync(ValidRequest());

        Assert.That(PublishedSubmittedEvents(), Is.EqualTo(new[]
        {
            new ApplicationSubmitted
            {
                ApplicationId = 50001,
                CandidateId = 2005,
                OfferId = 101,
                EmployerId = 3,
                Source = "search",
                SubmittedAt = Time.GetUtcNow(),
            },
        }));
    }

    [Test]
    public async Task Submit_accepts_empty_cover_letter()
    {
        OffersApi.GivenOffer(101);

        var response = await Api.SubmitApplicationAsync(ValidRequest() with { CoverLetter = null });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var submitted = await response.ReadJsonAsync<SubmittedApplication>();
        Assert.That((await Applications.FindAsync(submitted.Id))!.CoverLetter, Is.Empty);
    }

    [Test]
    public async Task Candidate_may_apply_to_the_same_offer_more_than_once()
    {
        OffersApi.GivenOffer(101);

        var first = await (await Api.SubmitApplicationAsync(ValidRequest())).ReadJsonAsync<SubmittedApplication>();
        var second = await (await Api.SubmitApplicationAsync(ValidRequest())).ReadJsonAsync<SubmittedApplication>();

        Assert.That(new[] { first.Id, second.Id }, Is.EqualTo(new[] { 50001, 50002 }));
    }

    [Test]
    public async Task Submit_without_consent_returns_400_and_does_not_call_offers()
    {
        OffersApi.GivenOffer(101);

        var response = await Api.SubmitApplicationAsync(ValidRequest() with { ConsentCurrentRecruitment = false });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Nieprawidłowe dane"));
        Assert.That(problem.Errors!["consentCurrentRecruitment"],
            Is.EqualTo(new[] { "Zgoda na udział w rekrutacji jest wymagana." }));
        Assert.That(OffersApi.RequestCount, Is.Zero);
    }

    [Test]
    public async Task Submit_with_too_long_cover_letter_and_unknown_source_returns_400()
    {
        var response = await Api.SubmitApplicationAsync(
            ValidRequest() with { CoverLetter = new string('a', 4001), Source = "newsletter" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Errors!.Keys, Is.EquivalentTo(new[] { "coverLetter", "source" }));
    }

    [Test]
    public async Task Submit_returns_404_when_offer_does_not_exist()
    {
        var response = await Api.SubmitApplicationAsync(ValidRequest());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Detail, Is.EqualTo("Nie znaleziono ogłoszenia."));
    }

    [TestCase("expired")]
    [TestCase("archived")]
    [TestCase("draft")]
    public async Task Submit_returns_409_when_offer_does_not_accept_applications(string status)
    {
        OffersApi.GivenOffer(101, status: status);

        var response = await Api.SubmitApplicationAsync(ValidRequest());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Konflikt"));
        Assert.That(problem.Detail, Is.EqualTo("Ogłoszenie nie przyjmuje już aplikacji."));
        Assert.That(await Applications.FindAsync(50001), Is.Null);
        Assert.That(await Harness.Published.Any<ApplicationSubmitted>(), Is.False);
    }

    [Test]
    public async Task Submit_without_candidate_header_returns_401()
    {
        var response = await Api.WithoutDemoUser().SubmitApplicationAsync(ValidRequest());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Brak użytkownika demo"));
    }

    [Test]
    public async Task List_returns_applications_of_header_candidate_newest_first()
    {
        var now = Time.GetUtcNow();
        var older = await Applications.GivenApplicationAsync(offerId: 103, candidateId: 2001, submittedAt: now.AddDays(-20));
        var newer = await Applications.GivenApplicationAsync(offerId: 101, candidateId: 2001, stage: "interview",
            submittedAt: now.AddDays(-2), viewedAt: now.AddDays(-1));
        await Applications.GivenApplicationAsync(offerId: 101, candidateId: 2002);

        var response = await Api.AsCandidate(2001).ListCandidateApplicationsAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var list = await response.ReadJsonAsync<CandidateApplicationListResponse>();
        Assert.That(list.Items, Is.EqualTo(new[]
        {
            new CandidateApplicationItem
            {
                Id = newer, OfferId = 101, Stage = "interview", SubmittedAt = now.AddDays(-2), UpdatedAt = now.AddDays(-1),
            },
            new CandidateApplicationItem
            {
                Id = older, OfferId = 103, Stage = "new", SubmittedAt = now.AddDays(-20), UpdatedAt = now.AddDays(-20),
            },
        }));
    }

    [Test]
    public async Task List_is_empty_for_candidate_without_applications()
    {
        await Applications.GivenApplicationAsync(candidateId: 2002);

        var list = await (await Api.AsCandidate(2001).ListCandidateApplicationsAsync())
            .ReadJsonAsync<CandidateApplicationListResponse>();

        Assert.That(list.Items, Is.Empty);
    }

    [Test]
    public async Task List_with_non_numeric_candidate_header_returns_401()
    {
        var response = await Api.WithDemoHeaders((ApplicationsApiClient.CandidateIdHeader, "abc"))
            .ListCandidateApplicationsAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    private List<ApplicationSubmitted> PublishedSubmittedEvents() =>
        Harness.Published.Select<ApplicationSubmitted>().Select(message => message.Context.Message).ToList();

    private static ApplicationRequest ValidRequest() => new()
    {
        OfferId = 101,
        Source = "search",
        CoverLetter = "Chętnie dołączę do zespołu.",
        ConsentCurrentRecruitment = true,
    };
}
