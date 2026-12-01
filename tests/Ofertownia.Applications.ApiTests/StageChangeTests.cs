using System.Net;
using Ofertownia.Applications.ApiTests.Clients;
using Ofertownia.Applications.ApiTests.Infrastructure;
using Ofertownia.Applications.ApiTests.Steps;
using Ofertownia.Applications.Contracts;
using Ofertownia.Events;

namespace Ofertownia.Applications.ApiTests;

public sealed class StageChangeTests : ApiTestBase
{
    [Test]
    public async Task Changing_stage_updates_application_and_records_history_with_user_from_header()
    {
        var id = await Applications.GivenApplicationAsync(stage: "in_review");
        Time.Advance(TimeSpan.FromHours(2));

        var response = await Api.AsEmployer(1, 12).ChangeStageAsync(id, "interview");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await response.ReadJsonAsync<StageChangeResponse>(),
            Is.EqualTo(new StageChangeResponse { Id = id, Stage = "interview", Changed = true }));
        var stored = await Applications.FindAsync(id);
        Assert.That(stored!.Stage, Is.EqualTo("interview"));
        Assert.That(stored.UpdatedAt, Is.EqualTo(Time.GetUtcNow()));
        Assert.That(await Applications.StageChangesOfAsync(id), Is.EqualTo(new[]
        {
            new StoredStageChange
            {
                ApplicationId = id, FromStage = "in_review", ToStage = "interview", ChangedByUserId = 12,
                ChangedAt = Time.GetUtcNow(),
            },
        }));
    }

    [Test]
    public async Task Changing_stage_publishes_ApplicationStageChanged_with_stage_before_and_after()
    {
        var id = await Applications.GivenApplicationAsync(offerId: 107, employerId: 1, candidateId: 2010, stage: "offer");
        // Finer than the microseconds the database keeps, so the event must carry the stored time.
        Time.Advance(TimeSpan.FromTicks(1_234_567));

        await Api.ChangeStageAsync(id, "hired");

        var history = (await Applications.StageChangesOfAsync(id)).Single();
        Assert.That(history.ChangedAt, Is.EqualTo(Time.GetUtcNow()).Within(TimeSpan.FromMicroseconds(1)));
        Assert.That(PublishedStageChangedEvents(), Is.EqualTo(new[]
        {
            new ApplicationStageChanged
            {
                ApplicationId = id,
                CandidateId = 2010,
                OfferId = 107,
                EmployerId = 1,
                FromStage = "offer",
                ToStage = "hired",
                ChangedAt = history.ChangedAt,
            },
        }));
    }

    [Test]
    public async Task Each_real_change_publishes_one_event()
    {
        var id = await Applications.GivenApplicationAsync(stage: "new");

        await Api.ChangeStageAsync(id, "in_review");
        await Api.ChangeStageAsync(id, "in_review");
        await Api.ChangeStageAsync(id, "interview");

        Assert.That(PublishedStageChangedEvents().Select(e => (e.FromStage, e.ToStage)),
            Is.EqualTo(new[] { ("new", "in_review"), ("in_review", "interview") }));
        Assert.That((await Applications.StageChangesOfAsync(id)).Select(c => (c.FromStage, c.ToStage)),
            Is.EqualTo(new[] { ("new", "in_review"), ("in_review", "interview") }));
    }

    [Test]
    public async Task Rejecting_is_a_change_to_stage_rejected()
    {
        var id = await Applications.GivenApplicationAsync(stage: "new");

        var response = await Api.ChangeStageAsync(id, "rejected");

        Assert.That((await response.ReadJsonAsync<StageChangeResponse>()).Changed, Is.True);
        Assert.That((await Applications.StageChangesOfAsync(id)).Single().ToStage, Is.EqualTo("rejected"));
    }

    [Test]
    public async Task Same_stage_returns_200_unchanged_without_history_row()
    {
        var id = await Applications.GivenApplicationAsync(stage: "interview");
        var before = await Applications.FindAsync(id);
        Time.Advance(TimeSpan.FromHours(2));

        var response = await Api.ChangeStageAsync(id, "interview");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await response.ReadJsonAsync<StageChangeResponse>(),
            Is.EqualTo(new StageChangeResponse { Id = id, Stage = "interview", Changed = false }));
        Assert.That(await Applications.StageChangesOfAsync(id), Is.Empty);
        Assert.That(await Applications.FindAsync(id), Is.EqualTo(before));
        Assert.That(await Harness.Published.Any<ApplicationStageChanged>(), Is.False);
    }

    [TestCase("archived")]
    [TestCase("Interview")]
    [TestCase(null)]
    public async Task Unknown_stage_returns_400(string? stage)
    {
        var id = await Applications.GivenApplicationAsync(stage: "new");

        var response = await Api.ChangeStageAsync(id, stage);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Errors, Does.ContainKey("stage"));
        Assert.That((await Applications.FindAsync(id))!.Stage, Is.EqualTo("new"));
    }

    [Test]
    public async Task Application_of_another_employer_returns_404_and_stays_unchanged()
    {
        var id = await Applications.GivenApplicationAsync(offerId: 108, employerId: 2, stage: "new");

        var response = await Api.AsEmployer(1, 11).ChangeStageAsync(id, "rejected");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Detail, Is.EqualTo("Nie znaleziono aplikacji."));
        Assert.That((await Applications.FindAsync(id))!.Stage, Is.EqualTo("new"));
        Assert.That(await Applications.StageChangesOfAsync(id), Is.Empty);
        Assert.That(await Harness.Published.Any<ApplicationStageChanged>(), Is.False);
    }

    [Test]
    public async Task Missing_application_returns_404()
    {
        var response = await Api.ChangeStageAsync(99999, "interview");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Changing_stage_without_employer_headers_returns_401()
    {
        var id = await Applications.GivenApplicationAsync();

        var response = await Api.WithDemoHeaders(
            (ApplicationsApiClient.EmployerIdHeader, "1"), (ApplicationsApiClient.UserIdHeader, "osoba"))
            .ChangeStageAsync(id, "interview");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    private List<ApplicationStageChanged> PublishedStageChangedEvents() =>
        Harness.Published.Select<ApplicationStageChanged>().Select(message => message.Context.Message).ToList();
}
