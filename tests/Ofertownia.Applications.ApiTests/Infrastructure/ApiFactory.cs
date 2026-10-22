using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Ofertownia.Applications.Candidates;
using Ofertownia.Applications.Offers;

namespace Ofertownia.Applications.ApiTests.Infrastructure;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public static readonly DateTimeOffset StartTime = new(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);

    public FakeTimeProvider Time { get; } = new(StartTime);

    public StubHttpHandler OffersHttp { get; } = new();

    public StubHttpHandler CandidatesHttp { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Database", PostgresContainer.ConnectionString);
        builder.UseSetting("Seed:Enabled", "false");
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        builder.UseSetting("Services:Offers", "http://offers.test");
        builder.UseSetting("Services:Candidates", "http://candidates.test");

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Time);
            services.AddHttpClient<OffersClient>().ConfigurePrimaryHttpMessageHandler(() => OffersHttp);
            services.AddHttpClient<CandidatesClient>().ConfigurePrimaryHttpMessageHandler(() => CandidatesHttp);
            services.AddMassTransitTestHarness(bus => bus.SetTestTimeouts(testInactivityTimeout: TimeSpan.FromSeconds(1)));
        });
    }
}
