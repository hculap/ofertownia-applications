namespace Ofertownia.Applications;

/// <summary>Validated application of a candidate, before it is saved.</summary>
public sealed record NewApplication(int OfferId, string Source, string CoverLetter);
