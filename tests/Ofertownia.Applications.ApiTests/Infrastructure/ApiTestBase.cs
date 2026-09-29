using Dapper;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using Ofertownia.Applications.ApiTests.Clients;
using Ofertownia.Applications.ApiTests.Steps;

namespace Ofertownia.Applications.ApiTests.Infrastructure;

/// <summary>
/// Starts a fresh API host for every test against the shared Postgres container
/// and empties all tables before the test runs.
/// </summary>
public abstract class ApiTestBase
{
    protected ApiFactory Factory { get; private set; } = null!;
    protected ApplicationsApiClient Api { get; private set; } = null!;
    protected ApplicationSteps Applications { get; private set; } = null!;
    protected FormViewSteps FormViews { get; private set; } = null!;
    protected FakeOffersApi OffersApi { get; private set; } = null!;
    protected FakeCandidatesApi CandidatesApi { get; private set; } = null!;
    protected FakeTimeProvider Time => Factory.Time;
    protected ITestHarness Harness => Factory.Services.GetTestHarness();
    protected NpgsqlDataSource Database => Factory.Services.GetRequiredService<NpgsqlDataSource>();

    [SetUp]
    public async Task StartApiAsync()
    {
        Factory = new ApiFactory();
        Api = new ApplicationsApiClient(Factory.CreateClient());
        Applications = new ApplicationSteps(Database, Time);
        FormViews = new FormViewSteps(Database);
        OffersApi = new FakeOffersApi(Factory.OffersHttp);
        CandidatesApi = new FakeCandidatesApi(Factory.CandidatesHttp);
        await TruncateAllTablesAsync();
    }

    [TearDown]
    public async Task StopApiAsync()
    {
        await Factory.DisposeAsync();
    }

    private async Task TruncateAllTablesAsync()
    {
        await using var connection = await Database.OpenConnectionAsync();
        var tables = (await connection.QueryAsync<string>(
            """
            select quote_ident(tablename)
            from pg_tables
            where schemaname = 'public' and tablename <> 'schema_versions'
            """)).ToList();

        if (tables.Count > 0)
        {
            await connection.ExecuteAsync($"truncate {string.Join(", ", tables)} restart identity cascade");
        }
    }
}
