using System.Globalization;

namespace Ofertownia.Applications.Api.Http;

/// <summary>
/// Candidate taken from the demo header. There is no login: the web layer sets the header
/// and the service trusts it.
/// </summary>
public sealed record DemoCandidate(int CandidateId)
{
    public const string CandidateIdHeader = "X-Demo-Candidate-Id";

    public static DemoCandidate? FromHeaders(IHeaderDictionary headers) =>
        int.TryParse(headers[CandidateIdHeader], NumberStyles.None, CultureInfo.InvariantCulture, out var candidateId)
            ? new DemoCandidate(candidateId)
            : null;

    public static ValueTask<DemoCandidate?> BindAsync(HttpContext context) =>
        ValueTask.FromResult(FromHeaders(context.Request.Headers));
}

public static class DemoCandidateEndpointExtensions
{
    /// <summary>Returns 401 problem details when the candidate demo header is missing or not numeric.</summary>
    public static TBuilder RequireDemoCandidate<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.AddEndpointFilter(async (context, next) =>
        {
            if (DemoCandidate.FromHeaders(context.HttpContext.Request.Headers) is null)
            {
                return ApiProblems.MissingDemoUser(
                    $"Wymagany jest nagłówek {DemoCandidate.CandidateIdHeader} z identyfikatorem liczbowym.");
            }

            return await next(context);
        });
}
