using System.Net;
using Ofertownia.Applications.ApiTests.Clients;
using Ofertownia.Applications.ApiTests.Infrastructure;
using Ofertownia.Applications.ApiTests.Steps;
using Ofertownia.Applications.Contracts;
using Ofertownia.Events;

namespace Ofertownia.Applications.ApiTests;

public sealed class BulkStageChangeTests : ApiTestBase
{
    [Test]
    public async Task Bulk_change_moves_applications_and_records_history_with_user_from_header()
    {
        OffersApi.GivenOffer(101, employerId: 1);
        var ids = new[] { await Applications.GivenApplicationAsync(), await Applications.GivenApplicationAsync(stage: "interview") };
        Time.Advance(TimeSpan.FromHours(2));

        var response = await Api.AsEmployer(1, 12).ChangeStageForOfferAsync(101, ids, "rejected");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await response.ReadJsonAsync<BulkStageChangeResponse>(),
            Is.EqualTo(new BulkStageChangeResponse { OfferId = 101, Stage = "rejected", Changed = 2, Skipped = 0 }));
        foreach (var (id, fromStage) in ids.Zip(new[] { "new", "interview" }))
        {
            var stored = await Applications.FindAsync(id);
            Assert.That(stored!.Stage, Is.EqualTo("rejected"));
            Assert.That(stored.UpdatedAt, Is.EqualTo(Time.GetUtcNow()));
            Assert.That(await Applications.StageChangesOfAsync(id), Is.EqualTo(new[]
            {
                new StoredStageChange
                {
                    ApplicationId = id, FromStage = fromStage, ToStage = "rejected", ChangedByUserId = 12,
                    ChangedAt = Time.GetUtcNow(),
                },
            }));
        }
    }

    [Test]
    public async Task Bulk_change_publishes_one_event_per_changed_application()
    {
        OffersApi.GivenOffer(101, employerId: 1);
        var first = await Applications.GivenApplicationAsync(candidateId: 2003);
        var second = await Applications.GivenApplicationAsync(candidateId: 2004, stage: "in_review");

        await Api.ChangeStageForOfferAsync(101, [first, second], "interview");

        var events = Harness.Published.Select<ApplicationStageChanged>().Select(message => message.Context.Message);
        Assert.That(events.Select(e => (e.ApplicationId, e.CandidateId, e.OfferId, e.EmployerId, e.FromStage, e.ToStage)),
            Is.EquivalentTo(new[]
            {
                (first, 2003, 101, 1, "new", "interview"),
                (second, 2004, 101, 1, "in_review", "interview"),
            }));
    }

    [Test]
    public async Task Applications_already_in_target_stage_are_counted_as_skipped()
    {
        OffersApi.GivenOffer(101, employerId: 1);
        var moved = await Applications.GivenApplicationAsync(stage: "new");
        var already = await Applications.GivenApplicationAsync(stage: "in_review");

        var response = await Api.ChangeStageForOfferAsync(101, [moved, already, already], "in_review");

        var result = await response.ReadJsonAsync<BulkStageChangeResponse>();
        Assert.That((result.Changed, result.Skipped), Is.EqualTo((1, 1)));
        Assert.That((await Applications.FindAsync(moved))!.Stage, Is.EqualTo("in_review"));
        Assert.That((await Applications.FindAsync(already))!.Stage, Is.EqualTo("in_review"));
    }
}
