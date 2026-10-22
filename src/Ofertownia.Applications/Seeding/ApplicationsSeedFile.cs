using System.Text.Json;

namespace Ofertownia.Applications.Seeding;

/// <summary>Shape of <c>applications-seed.json</c>. Timestamps are relative, see <see cref="SeedTime"/>.</summary>
public sealed record ApplicationsSeedFile
{
    public int Format { get; init; }
    public required IReadOnlyList<ApplicationSeed> Applications { get; init; }
    public required IReadOnlyList<StageChangeSeed> StageChanges { get; init; }

    /// <summary>Compact rows: <c>[offerId, viewedAt, source, candidateId or null]</c>.</summary>
    public required IReadOnlyList<JsonElement[]> FormViews { get; init; }
}

public sealed record ApplicationSeed(
    int Id,
    int OfferId,
    int EmployerId,
    int CandidateId,
    string Source,
    string Stage,
    short? Rating,
    string CoverLetter,
    string SubmittedAt,
    string? ViewedAt);

public sealed record StageChangeSeed(
    int ApplicationId,
    string FromStage,
    string ToStage,
    int? ChangedByUserId,
    string ChangedAt);
