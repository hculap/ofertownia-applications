using System.Globalization;
using Dapper;
using Microsoft.AspNetCore.Mvc.Testing;
using Ofertownia.Applications.ApiTests.Clients;
using Ofertownia.Applications.ApiTests.Infrastructure;
using Ofertownia.Applications.Contracts;

namespace Ofertownia.Applications.ApiTests;

public sealed class SeedLoaderTests : ApiTestBase
{
    private static readonly DateOnly DataDay = new(2026, 11, 20);

    private static string SeedDirectory => Path.Combine(TestContext.CurrentContext.TestDirectory, "seed");

    [Test]
    public async Task Seed_loads_demo_data_into_empty_database()
    {
        await using var seeded = WithSeed(DataDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        seeded.CreateClient();

        Assert.That(await CountAsync("applications"), Is.EqualTo(693));
        Assert.That(await CountAsync("stage_changes"), Is.EqualTo(1232));
        Assert.That(await CountAsync("form_views"), Is.EqualTo(3032));
    }

    [Test]
    public async Task Seed_resolves_timestamps_against_data_day()
    {
        await using var seeded = WithSeed(DataDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        var api = new ApplicationsApiClient(seeded.CreateClient());

        var details = await (await api.AsEmployer(1, 11).GetApplicationAsync(30001)).ReadJsonAsync<ApplicationDetails>();
        var own = await (await api.AsCandidate(2001).ListCandidateApplicationsAsync())
            .ReadJsonAsync<CandidateApplicationListResponse>();

        Assert.That(details.SubmittedAt, Is.EqualTo(new DateTimeOffset(2026, 11, 3, 16, 6, 0, TimeSpan.Zero)));
        Assert.That(details.ViewedAt, Is.EqualTo(new DateTimeOffset(2026, 11, 6, 8, 31, 0, TimeSpan.Zero)));
        Assert.That(details.StageHistory.Single(), Is.EqualTo(new StageHistoryEntry
        {
            FromStage = "new",
            ToStage = "in_review",
            ChangedByUserId = 11,
            ChangedAt = new DateTimeOffset(2026, 11, 6, 10, 1, 0, TimeSpan.Zero),
        }));
        Assert.That(own.Items.Single(item => item.Id == 30001).UpdatedAt,
            Is.EqualTo(new DateTimeOffset(2026, 11, 6, 10, 1, 0, TimeSpan.Zero)));
    }

    [Test]
    public async Task Seed_keeps_identity_of_new_applications_starting_at_50001()
    {
        OffersApi.GivenOffer(101);
        await using var seeded = WithSeed(DataDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        var api = new ApplicationsApiClient(seeded.CreateClient());

        var submitted = await (await api.SubmitApplicationAsync(new ApplicationRequest
        {
            OfferId = 101,
            Source = "list",
            CoverLetter = "Dzień dobry, przesyłam zgłoszenie.",
            ConsentCurrentRecruitment = true,
        })).ReadJsonAsync<SubmittedApplication>();

        Assert.That(submitted.Id, Is.EqualTo(50001));
    }

    [Test]
    public async Task Seed_is_skipped_when_database_is_not_empty()
    {
        await Applications.GivenApplicationAsync();

        await using var seeded = WithSeed(DataDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        seeded.CreateClient();

        Assert.That(await CountAsync("applications"), Is.EqualTo(1));
        Assert.That(await CountAsync("form_views"), Is.Zero);
    }

    [Test]
    public async Task Start_fails_when_seed_is_enabled_without_data_day()
    {
        await using var seeded = WithSeed(dataDay: null);

        Assert.That(() => seeded.CreateClient(), Throws.Exception.With.Message.Contains("Seed:DataDay"));
    }

    private WebApplicationFactory<Program> WithSeed(string? dataDay) =>
        Factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Seed:Enabled", "true");
            builder.UseSetting("Seed:Path", SeedDirectory);
            // Always set, so a Seed__DataDay variable from the shell cannot fill in a missing value.
            builder.UseSetting("Seed:DataDay", dataDay ?? "");
        });

    private async Task<long> CountAsync(string table)
    {
        await using var connection = await Database.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<long>($"select count(*) from {table}");
    }
}
