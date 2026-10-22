using System.Globalization;
using System.Text.Json;
using Dapper;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using NpgsqlTypes;

namespace Ofertownia.Applications.Seeding;

/// <summary>
/// Loads demo data from <c>applications-seed.json</c> on start, but only into an empty database
/// and only when <c>Seed:Enabled</c> is true. Everything is inserted in one transaction.
/// </summary>
public sealed class SeedLoader(
    NpgsqlDataSource dataSource,
    IOptions<SeedOptions> options,
    IHostEnvironment environment,
    ILogger<SeedLoader> logger)
{
    public const string FileName = "applications-seed.json";
    private const int SupportedFormat = 1;

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            return;
        }

        var time = new SeedTime(SeedTime.ParseDataDay(settings.DataDay));

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var hasApplications = await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "select exists (select 1 from applications)", cancellationToken: cancellationToken));
        if (hasApplications)
        {
            logger.LogInformation("Seed skipped: database not empty");
            return;
        }

        var seed = await ReadAsync(Path.Combine(environment.ContentRootPath, settings.Path, FileName), cancellationToken);

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await InsertApplicationsAsync(connection, transaction, seed, time, cancellationToken);
        await InsertStageChangesAsync(connection, transaction, seed, time, cancellationToken);
        await CopyFormViewsAsync(connection, seed, time, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Seed loaded for data day {DataDay}: {Applications} applications, {StageChanges} stage changes, {FormViews} form views",
            time.DataDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            seed.Applications.Count,
            seed.StageChanges.Count,
            seed.FormViews.Count);
    }

    private static async Task<ApplicationsSeedFile> ReadAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var seed = await JsonSerializer.DeserializeAsync<ApplicationsSeedFile>(stream, JsonSerializerOptions.Web, cancellationToken)
            ?? throw new InvalidOperationException($"Seed file '{path}' is empty.");

        return seed.Format == SupportedFormat
            ? seed
            : throw new InvalidOperationException($"Seed file '{path}' has unsupported format {seed.Format}.");
    }

    private static async Task InsertApplicationsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        ApplicationsSeedFile seed,
        SeedTime time,
        CancellationToken cancellationToken)
    {
        var lastStageChanges = LastStageChangeOfEachApplication(seed, time);
        var rows = seed.Applications.Select(application => new
        {
            application.Id,
            application.OfferId,
            application.EmployerId,
            application.CandidateId,
            application.Source,
            application.Stage,
            application.Rating,
            application.CoverLetter,
            SubmittedAt = time.Resolve(application.SubmittedAt),
            ViewedAt = time.ResolveOptional(application.ViewedAt),
            UpdatedAt = LastChangeOf(application, lastStageChanges, time),
        });

        await connection.ExecuteAsync(new CommandDefinition(
            """
            insert into applications (id, offer_id, employer_id, candidate_id, source, stage, rating, cover_letter,
                                      submitted_at, viewed_at, updated_at)
            values (@Id, @OfferId, @EmployerId, @CandidateId, @Source, @Stage, @Rating, @CoverLetter,
                    @SubmittedAt, @ViewedAt, @UpdatedAt)
            """,
            rows, transaction, cancellationToken: cancellationToken));
    }

    private static async Task InsertStageChangesAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        ApplicationsSeedFile seed,
        SeedTime time,
        CancellationToken cancellationToken)
    {
        var rows = seed.StageChanges.Select(change => new
        {
            change.ApplicationId,
            change.FromStage,
            change.ToStage,
            change.ChangedByUserId,
            ChangedAt = time.Resolve(change.ChangedAt),
        });

        await connection.ExecuteAsync(new CommandDefinition(
            """
            insert into stage_changes (application_id, from_stage, to_stage, changed_by_user_id, changed_at)
            values (@ApplicationId, @FromStage, @ToStage, @ChangedByUserId, @ChangedAt)
            """,
            rows, transaction, cancellationToken: cancellationToken));
    }

    private static async Task CopyFormViewsAsync(
        NpgsqlConnection connection, ApplicationsSeedFile seed, SeedTime time, CancellationToken cancellationToken)
    {
        await using var writer = await connection.BeginBinaryImportAsync(
            "copy form_views (offer_id, viewed_at, source, candidate_id) from stdin (format binary)", cancellationToken);

        foreach (var view in seed.FormViews)
        {
            await writer.StartRowAsync(cancellationToken);
            await writer.WriteAsync(view[0].GetInt32(), NpgsqlDbType.Integer, cancellationToken);
            await writer.WriteAsync(time.Resolve(view[1].GetString()!), NpgsqlDbType.TimestampTz, cancellationToken);
            await writer.WriteAsync(view[2].GetString()!, NpgsqlDbType.Text, cancellationToken);
            if (view[3].ValueKind == JsonValueKind.Null)
            {
                await writer.WriteNullAsync(cancellationToken);
            }
            else
            {
                await writer.WriteAsync(view[3].GetInt32(), NpgsqlDbType.Integer, cancellationToken);
            }
        }

        await writer.CompleteAsync(cancellationToken);
    }

    private static Dictionary<int, DateTimeOffset> LastStageChangeOfEachApplication(
        ApplicationsSeedFile seed, SeedTime time)
    {
        var lastChanges = new Dictionary<int, DateTimeOffset>();
        foreach (var change in seed.StageChanges)
        {
            var changedAt = time.Resolve(change.ChangedAt);
            if (!lastChanges.TryGetValue(change.ApplicationId, out var last) || changedAt > last)
            {
                lastChanges[change.ApplicationId] = changedAt;
            }
        }

        return lastChanges;
    }

    /// <summary>The seed has no <c>updated_at</c>: it is the latest of submission, first view and stage changes.</summary>
    private static DateTimeOffset LastChangeOf(
        ApplicationSeed application, IReadOnlyDictionary<int, DateTimeOffset> lastStageChanges, SeedTime time)
    {
        DateTimeOffset?[] changes =
        [
            time.Resolve(application.SubmittedAt),
            time.ResolveOptional(application.ViewedAt),
            lastStageChanges.TryGetValue(application.Id, out var lastStageChange) ? lastStageChange : null,
        ];
        return changes.Max()!.Value;
    }
}
