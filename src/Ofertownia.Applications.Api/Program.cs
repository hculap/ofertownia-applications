using System.Text.Json;
using System.Text.Json.Serialization;
using Dapper;
using Npgsql;
using Ofertownia.Applications.Api.Endpoints;
using Ofertownia.Applications.Api.Handlers;
using Ofertownia.Applications.Database;

DefaultTypeMap.MatchNamesWithUnderscores = true;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(sp =>
    NpgsqlDataSource.Create(sp.GetRequiredService<IConfiguration>().GetDatabaseConnectionString()));
builder.Services.AddDatabaseMigrations();

builder.Services.AddScoped<HealthHandler>();

var app = builder.Build();

app.Services.MigrateDatabase();

app.MapHealthEndpoints();

app.Run();

public partial class Program;
