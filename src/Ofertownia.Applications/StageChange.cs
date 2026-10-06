namespace Ofertownia.Applications;

/// <summary>
/// Result of moving an application to a stage. <see cref="Changed"/> is <c>false</c> when the application
/// was already in <see cref="ToStage"/>; then nothing was written.
/// </summary>
public sealed record StageChange(
    int ApplicationId,
    int CandidateId,
    int OfferId,
    int EmployerId,
    string FromStage,
    string ToStage,
    bool Changed,
    DateTimeOffset ChangedAt);
