using MassTransit;
using Ofertownia.Applications.Api.Http;
using Ofertownia.Applications.Candidates;
using Ofertownia.Applications.Contracts;
using Ofertownia.Applications.Offers;
using Ofertownia.Events;

namespace Ofertownia.Applications.Api.Handlers;

public sealed class EmployerApplicationsHandler(
    ApplicationsRepository applications,
    OffersClient offers,
    CandidatesClient candidates,
    IPublishEndpoint publishEndpoint,
    TimeProvider time,
    ILogger<EmployerApplicationsHandler> logger)
{
    private const string OfferNotFound = "Nie znaleziono ogłoszenia.";
    private const string ApplicationNotFound = "Nie znaleziono aplikacji.";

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

    public async Task<IResult> GetAsync(DemoEmployer employer, int id, CancellationToken cancellationToken)
    {
        var row = await applications.FindForEmployerAsync(employer.EmployerId, id, cancellationToken);
        if (row is null)
        {
            return ApiProblems.NotFound(ApplicationNotFound);
        }

        var history = await applications.ListStageChangesAsync(id, cancellationToken);
        var summary = await candidates.GetSummaryAsync(row.CandidateId, cancellationToken)
            ?? CandidateSummary.Unknown(row.CandidateId);

        return TypedResults.Ok(new ApplicationDetails
        {
            Id = row.Id,
            OfferId = row.OfferId,
            Candidate = ToCandidate(summary),
            CoverLetter = row.CoverLetter,
            Source = row.Source,
            Stage = row.Stage,
            Rating = row.Rating,
            SubmittedAt = row.SubmittedAt,
            ViewedAt = row.ViewedAt,
            StageHistory = history.Select(change => new StageHistoryEntry
            {
                FromStage = change.FromStage,
                ToStage = change.ToStage,
                ChangedByUserId = change.ChangedByUserId,
                ChangedAt = change.ChangedAt,
            }).ToList(),
        });
    }

    public async Task<IResult> MarkViewedAsync(DemoEmployer employer, int id, CancellationToken cancellationToken)
    {
        var found = await applications.MarkViewedAsync(employer.EmployerId, id, time.GetUtcNow(), cancellationToken);
        return found ? TypedResults.NoContent() : ApiProblems.NotFound(ApplicationNotFound);
    }

    public async Task<IResult> ChangeStageAsync(
        DemoEmployer employer, int id, StageRequest request, CancellationToken cancellationToken)
    {
        if (!ApplicationStage.IsKnown(request.Stage))
        {
            return ApiProblems.Validation(ValidationErrors.For("stage", ApplicationStage.UnknownMessage));
        }

        var change = await applications.ChangeStageAsync(
            employer.EmployerId, id, request.Stage!, employer.UserId, time.GetUtcNow(), cancellationToken);
        if (change is null)
        {
            return ApiProblems.NotFound(ApplicationNotFound);
        }

        if (change.Changed)
        {
            await publishEndpoint.Publish(new ApplicationStageChanged
            {
                ApplicationId = change.ApplicationId,
                CandidateId = change.CandidateId,
                OfferId = change.OfferId,
                EmployerId = change.EmployerId,
                FromStage = change.FromStage,
                ToStage = change.ToStage,
                ChangedAt = change.ChangedAt,
            }, cancellationToken);

            logger.LogInformation(
                "Application {ApplicationId} moved from {FromStage} to {ToStage} by employer {EmployerId}, user {UserId}",
                id, change.FromStage, change.ToStage, employer.EmployerId, employer.UserId);
        }

        return TypedResults.Ok(new StageChangeResponse { Id = id, Stage = change.ToStage, Changed = change.Changed });
    }

    public async Task<IResult> ChangeStageForOfferAsync(
        DemoEmployer employer, int offerId, BulkStageRequest request, CancellationToken cancellationToken)
    {
        if (!ApplicationStage.IsKnown(request.Stage))
        {
            return ApiProblems.Validation(ValidationErrors.For("stage", ApplicationStage.UnknownMessage));
        }

        if (request.ApplicationIds is not { Count: > 0 })
        {
            return ApiProblems.Validation(ValidationErrors.For("applicationIds", "Wskaż co najmniej jedną aplikację."));
        }

        var offer = await offers.GetOfferAsync(offerId, cancellationToken);
        if (offer is null || offer.EmployerId != employer.EmployerId)
        {
            return ApiProblems.NotFound(OfferNotFound);
        }

        var changed = 0;
        var skipped = 0;
        foreach (var applicationId in request.ApplicationIds.Distinct())
        {
            var change = await MoveApplicationAsync(employer, offerId, applicationId, request.Stage!, cancellationToken);
            if (change is null)
            {
                continue;
            }

            if (change.Changed)
            {
                changed++;
            }
            else
            {
                skipped++;
            }
        }

        return TypedResults.Ok(new BulkStageChangeResponse
        {
            OfferId = offerId,
            Stage = request.Stage!,
            Changed = changed,
            Skipped = skipped,
        });
    }

    public async Task<IResult> RateAsync(
        DemoEmployer employer, int id, RatingRequest request, CancellationToken cancellationToken)
    {
        if (!ApplicationRating.IsValid(request.Rating))
        {
            return ApiProblems.Validation(ValidationErrors.For("rating", ApplicationRating.InvalidMessage));
        }

        var rating = request.Rating!.Value;
        if (!await applications.RateAsync(employer.EmployerId, id, rating, time.GetUtcNow(), cancellationToken))
        {
            return ApiProblems.NotFound(ApplicationNotFound);
        }

        logger.LogInformation("Application {ApplicationId} rated {Rating} by employer {EmployerId}, user {UserId}",
            id, rating, employer.EmployerId, employer.UserId);
        return TypedResults.Ok(new RatingResponse { Id = id, Rating = rating });
    }

    private async Task<StageChange?> MoveApplicationAsync(
        DemoEmployer employer, int offerId, int applicationId, string stage, CancellationToken cancellationToken)
    {
        var offer = await offers.GetOfferAsync(offerId, cancellationToken);
        if (offer is null || offer.EmployerId != employer.EmployerId)
        {
            return null;
        }

        var change = await applications.MoveToStageAsync(
            applicationId, stage, employer.UserId, time.GetUtcNow(), cancellationToken);
        if (change is null)
        {
            return null;
        }

        await publishEndpoint.Publish(new ApplicationStageChanged
        {
            ApplicationId = change.ApplicationId,
            CandidateId = change.CandidateId,
            OfferId = change.OfferId,
            EmployerId = change.EmployerId,
            FromStage = change.FromStage,
            ToStage = change.ToStage,
            ChangedAt = change.ChangedAt,
        }, cancellationToken);

        var candidate = await candidates.GetSummaryAsync(change.CandidateId, cancellationToken)
            ?? CandidateSummary.Unknown(change.CandidateId);
        logger.LogInformation(
            "Application {ApplicationId} of {CandidateName} moved from {FromStage} to {ToStage} by employer {EmployerId}, user {UserId}",
            applicationId, candidate.DisplayName, change.FromStage, change.ToStage, employer.EmployerId, employer.UserId);
        return change;
    }

    private static ApplicationCandidate ToCandidate(CandidateSummary summary) => new()
    {
        Id = summary.Id,
        DisplayName = summary.DisplayName,
        City = summary.City,
        Anonymized = summary.Anonymized,
    };
}
