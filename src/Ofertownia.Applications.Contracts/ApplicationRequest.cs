namespace Ofertownia.Applications.Contracts;

/// <summary>Body of submitting an application. Fields are nullable so that validation can report them.</summary>
public sealed record ApplicationRequest
{
    public int? OfferId { get; init; }
    public string? Source { get; init; }
    public string? CoverLetter { get; init; }
    public bool? ConsentCurrentRecruitment { get; init; }
}
