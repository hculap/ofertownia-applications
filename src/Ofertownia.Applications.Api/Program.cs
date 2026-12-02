using System.Text.Json;
using System.Text.Json.Serialization;
using Dapper;
using MassTransit;
using Npgsql;
using Ofertownia.Applications.Api.Endpoints;
using Ofertownia.Applications.Api.Handlers;
using Ofertownia.Applications.Api.Http;
using Ofertownia.Applications.Api.Messaging;
using Ofertownia.Applications;
using Ofertownia.Applications.Candidates;
using Ofertownia.Applications.Database;
using Ofertownia.Applications.FormViews;
using Ofertownia.Applications.Notes;
using Ofertownia.Applications.Offers;
using Ofertownia.Applications.Seeding;

DefaultTypeMap.MatchNamesWithUnderscores = true;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = PolishProblemTitles.Apply);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(sp =>
    NpgsqlDataSource.Create(sp.GetRequiredService<IConfiguration>().GetDatabaseConnectionString()));
builder.Services.AddDatabaseMigrations();

builder.Services.AddMassTransit(bus =>
{
    bus.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter("applications", false));
    bus.UsingRabbitMq((context, rabbit) =>
    {
        var options = context.GetRequiredService<IConfiguration>()
            .GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>() ?? new RabbitMqOptions();
        rabbit.Host(options.Host, "/", host =>
        {
            host.Username(options.Username);
            host.Password(options.Password);
        });
        rabbit.ConfigureEndpoints(context);
    });
});

builder.Services.AddHttpClient<OffersClient>((sp, client) =>
{
    client.BaseAddress = new Uri(sp.GetRequiredService<IConfiguration>()["Services:Offers"]
        ?? throw new InvalidOperationException("Services:Offers is not configured."));
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddHttpClient<CandidatesClient>((sp, client) =>
{
    client.BaseAddress = new Uri(sp.GetRequiredService<IConfiguration>()["Services:Candidates"]
        ?? throw new InvalidOperationException("Services:Candidates is not configured."));
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddSingleton<ApplicationsRepository>();
builder.Services.AddSingleton<FormViewsRepository>();
builder.Services.AddSingleton<ApplicationNotesRepository>();

builder.Services.Configure<SeedOptions>(builder.Configuration.GetSection(SeedOptions.SectionName));
builder.Services.AddSingleton<SeedLoader>();

builder.Services.AddScoped<HealthHandler>();
builder.Services.AddScoped<FormViewsHandler>();
builder.Services.AddScoped<CandidateApplicationsHandler>();
builder.Services.AddScoped<EmployerApplicationsHandler>();
builder.Services.AddScoped<ApplicationNotesHandler>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.Services.MigrateDatabase();
await app.Services.GetRequiredService<SeedLoader>().LoadAsync(app.Lifetime.ApplicationStopping);

app.MapHealthEndpoints();
app.MapFormViewsEndpoints();
app.MapCandidateApplicationsEndpoints();
app.MapEmployerApplicationsEndpoints();

app.Run();

public partial class Program;
