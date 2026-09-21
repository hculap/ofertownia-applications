namespace Ofertownia.Applications;

/// <summary>Recruitment stages of an application. Rejecting an application means moving it to <see cref="Rejected"/>.</summary>
public static class ApplicationStage
{
    public const string New = "new";
    public const string InReview = "in_review";
    public const string Interview = "interview";
    public const string Offer = "offer";
    public const string Hired = "hired";
    public const string Rejected = "rejected";

    public static readonly IReadOnlyList<string> All = [New, InReview, Interview, Offer, Hired, Rejected];

    public static bool IsKnown(string? stage) => stage is not null && All.Contains(stage);

    public static string UnknownMessage => $"Nieznany etap. Dozwolone wartości: {string.Join(", ", All)}.";
}
