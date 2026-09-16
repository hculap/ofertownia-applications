using System.Text.Json;
using System.Text.Json.Serialization;
using Dapper;
using Npgsql;
using Ofertownia.Applications.Api.Endpoints;
using Ofertownia.Applications.Api.Handlers;
using Ofertownia.Applications.Api.Http;
using Ofertownia.Applications.Database;
using Ofertownia.Applications.FormViews;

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

builder.Services.AddSingleton<FormViewsRepository>();

builder.Services.AddScoped<HealthHandler>();
builder.Services.AddScoped<FormViewsHandler>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.Services.MigrateDatabase();

app.MapHealthEndpoints();
app.MapFormViewsEndpoints();

app.Run();

public partial class Program;
