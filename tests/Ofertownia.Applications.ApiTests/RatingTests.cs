using System.Net;
using Ofertownia.Applications.ApiTests.Clients;
using Ofertownia.Applications.ApiTests.Infrastructure;
using Ofertownia.Applications.Contracts;

namespace Ofertownia.Applications.ApiTests;

public sealed class RatingTests : ApiTestBase
{
    [TestCase(1)]
    [TestCase(5)]
    public async Task Rating_is_saved_and_returned(int rating)
    {
        var id = await Applications.GivenApplicationAsync();
        Time.Advance(TimeSpan.FromMinutes(5));

        var response = await Api.RateAsync(id, rating);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await response.ReadJsonAsync<RatingResponse>(), Is.EqualTo(new RatingResponse { Id = id, Rating = rating }));
        var stored = await Applications.FindAsync(id);
        Assert.That(stored!.Rating, Is.EqualTo(rating));
        Assert.That(stored.UpdatedAt, Is.EqualTo(Time.GetUtcNow()));
    }

    [Test]
    public async Task Rating_can_be_changed_and_is_shown_in_details()
    {
        CandidatesApi.GivenCandidate(2001);
        var id = await Applications.GivenApplicationAsync(rating: 2);

        await Api.RateAsync(id, 4);

        var details = await (await Api.GetApplicationAsync(id)).ReadJsonAsync<ApplicationDetails>();
        Assert.That(details.Rating, Is.EqualTo(4));
    }

    [TestCase(0)]
    [TestCase(6)]
    [TestCase(-1)]
    [TestCase(null)]
    public async Task Rating_outside_1_to_5_returns_400(int? rating)
    {
        var id = await Applications.GivenApplicationAsync(rating: 3);

        var response = await Api.RateAsync(id, rating);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Errors!["rating"], Is.EqualTo(new[] { "Ocena musi być liczbą od 1 do 5." }));
        Assert.That((await Applications.FindAsync(id))!.Rating, Is.EqualTo(3));
    }

    [Test]
    public async Task Rating_application_of_another_employer_returns_404()
    {
        var id = await Applications.GivenApplicationAsync(offerId: 108, employerId: 2);

        var response = await Api.AsEmployer(1, 11).RateAsync(id, 5);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await Applications.FindAsync(id))!.Rating, Is.Null);
    }
}
