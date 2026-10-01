using Ofertownia.Applications.Api.Http;
using Ofertownia.Applications.Candidates;
using Ofertownia.Applications.Contracts;
using Ofertownia.Applications.Offers;

namespace Ofertownia.Applications.Api.Handlers;

public sealed class EmployerApplicationsHandler(
    ApplicationsRepository applications,
    OffersClient offers,
    CandidatesClient candidates)
{
    private const string OfferNotFound = "Nie znaleziono ogłoszenia.";

    public async Task<IResult> ListForOfferAsync(
        DemoEmployer employer, int offerId, string? stage, CancellationToken cancellationToken)
    {
        stage = string.IsNullOrEmpty(stage) ? null : stage;
        if (stage is not null && !ApplicationStage.IsKnown(stage))
        {
            return ApiProblems.Validation(ValidationErrors.For("stage", ApplicationStage.UnknownMessage));
        }

        var offer = await offers.GetOfferAsync(offerId, cancellationToken);
        if (offer is null || offer.EmployerId != employer.EmployerId)
        {
            return ApiProblems.NotFound(OfferNotFound);
        }

        var rows = await applications.ListForOfferAsync(offerId, stage, cancellationToken);
        var summaries = await candidates.GetSummariesAsync(
            rows.Select(row => row.CandidateId).Distinct().ToList(), cancellationToken);

        return TypedResults.Ok(new OfferApplicationListResponse
        {
            OfferId = offerId,
            Items = rows.Select(row => new OfferApplicationItem
            {
                Id = row.Id,
                Candidate = ToCandidate(summaries.GetValueOrDefault(row.CandidateId) ?? CandidateSummary.Unknown(row.CandidateId)),
                SubmittedAt = row.SubmittedAt,
                Source = row.Source,
                Stage = row.Stage,
                Rating = row.Rating,
                Viewed = row.ViewedAt is not null,
            }).ToList(),
        });
    }

    private static ApplicationCandidate ToCandidate(CandidateSummary summary) => new()
    {
        Id = summary.Id,
        DisplayName = summary.DisplayName,
        City = summary.City,
        Anonymized = summary.Anonymized,
    };
}
