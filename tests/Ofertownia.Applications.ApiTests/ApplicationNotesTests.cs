using System.Net;
using Ofertownia.Applications.ApiTests.Clients;
using Ofertownia.Applications.ApiTests.Infrastructure;
using Ofertownia.Applications.Contracts;

namespace Ofertownia.Applications.ApiTests;

public sealed class ApplicationNotesTests : ApiTestBase
{
    [Test]
    public async Task Adding_note_returns_201_with_trimmed_content_author_and_time()
    {
        var id = await Applications.GivenApplicationAsync();
        Time.Advance(TimeSpan.FromMinutes(30));

        var response = await Api.AsEmployer(1, 12).AddNoteAsync(id, "  Dzwoniłam, oddzwoni w piątek.  ");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var note = await response.ReadJsonAsync<ApplicationNote>();
        Assert.That(note with { Id = 0 }, Is.EqualTo(new ApplicationNote
        {
            Content = "Dzwoniłam, oddzwoni w piątek.", AuthorUserId = 12, CreatedAt = Time.GetUtcNow(),
        }));
        Assert.That(note.Id, Is.Positive);
        Assert.That(OffersApi.RequestCount + CandidatesApi.RequestCount, Is.Zero);
    }

    [Test]
    public async Task Notes_are_listed_newest_first_with_their_authors()
    {
        var id = await Applications.GivenApplicationAsync();
        var other = await Applications.GivenApplicationAsync(candidateId: 2002);
        var first = await (await Api.AsEmployer(1, 11).AddNoteAsync(id, "Zaprosić na rozmowę.")).ReadJsonAsync<ApplicationNote>();
        Time.Advance(TimeSpan.FromHours(1));
        var second = await (await Api.AsEmployer(1, 12).AddNoteAsync(id, "Rozmowa we wtorek o 10.")).ReadJsonAsync<ApplicationNote>();
        await Api.AddNoteAsync(other, "Notatka przy innej aplikacji.");

        var response = await Api.ListNotesAsync(id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var list = await response.ReadJsonAsync<ApplicationNoteListResponse>();
        Assert.That(list.ApplicationId, Is.EqualTo(id));
        Assert.That(list.Items, Is.EqualTo(new[] { second, first }));
        Assert.That(list.Items.Select(note => note.AuthorUserId), Is.EqualTo(new[] { 12, 11 }));
    }

    [Test]
    public async Task Adding_note_does_not_change_application_or_publish_events()
    {
        var id = await Applications.GivenApplicationAsync(stage: "in_review");
        var before = await Applications.FindAsync(id);
        Time.Advance(TimeSpan.FromHours(2));

        await Api.AddNoteAsync(id, "Czeka na odpowiedź w sprawie terminu.");

        Assert.That(await Applications.FindAsync(id), Is.EqualTo(before));
        Assert.That(before!.ViewedAt, Is.Null);
        Assert.That(await Harness.Published.Any<object>(), Is.False);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" \n ")]
    public async Task Empty_note_returns_400_and_is_not_saved(string? content)
    {
        var id = await Applications.GivenApplicationAsync();

        var response = await Api.AddNoteAsync(id, content);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var problem = await response.ReadProblemAsync();
        Assert.That(problem.Title, Is.EqualTo("Nieprawidłowe dane"));
        Assert.That(problem.Errors!["content"], Is.EqualTo(new[] { "Treść notatki musi mieć od 1 do 1000 znaków." }));
        Assert.That(await Applications.CountNotesAsync(id), Is.Zero);
    }

    [Test]
    public async Task Note_longer_than_1000_characters_after_trimming_returns_400()
    {
        var id = await Applications.GivenApplicationAsync();

        var accepted = await Api.AddNoteAsync(id, "  " + new string('a', 1000) + "  ");
        var rejected = await Api.AddNoteAsync(id, new string('a', 1001));

        Assert.That(accepted.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(rejected.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await rejected.ReadProblemAsync()).Errors, Does.ContainKey("content"));
        Assert.That(await Applications.CountNotesAsync(id), Is.EqualTo(1));
    }

    [Test]
    public async Task Note_with_nul_character_returns_400_and_is_not_saved()
    {
        var id = await Applications.GivenApplicationAsync();

        var response = await Api.AddNoteAsync(id, "Oddzwoni\0 w piątek.");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await response.ReadProblemAsync()).Errors!["content"],
            Is.EqualTo(new[] { "Treść notatki zawiera niedozwolony znak NUL." }));
        Assert.That(await Applications.CountNotesAsync(id), Is.Zero);
    }

    [Test]
    public async Task Notes_of_application_of_another_employer_return_404_like_missing_one()
    {
        var id = await Applications.GivenApplicationAsync(offerId: 108, employerId: 2);
        await Api.AsEmployer(2, 21).AddNoteAsync(id, "Notatka drugiej firmy.");

        var responses = new[]
        {
            await Api.AsEmployer(1, 11).AddNoteAsync(id, "Notatka spoza firmy."),
            await Api.AsEmployer(1, 11).ListNotesAsync(id),
            await Api.AsEmployer(1, 11).AddNoteAsync(99999, "Notatka."),
            await Api.AsEmployer(1, 11).ListNotesAsync(99999),
        };

        foreach (var response in responses)
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That((await response.ReadProblemAsync()).Detail, Is.EqualTo("Nie znaleziono aplikacji."));
        }

        Assert.That(await Applications.CountNotesAsync(id), Is.EqualTo(1));
    }

    [Test]
    public async Task Notes_without_employer_headers_return_401()
    {
        var id = await Applications.GivenApplicationAsync();

        var added = await Api.AsCandidate(2001).AddNoteAsync(id, "Notatka.");
        var listed = await Api.AsCandidate(2001).ListNotesAsync(id);

        Assert.That(added.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(listed.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await Applications.CountNotesAsync(id), Is.Zero);
    }
}
