using MassTransit;
using Ofertownia.Applications.Api.Http;
using Ofertownia.Applications.Contracts;
using Ofertownia.Applications.Offers;
using Ofertownia.Events;

namespace Ofertownia.Applications.Api.Handlers;

public sealed class CandidateApplicationsHandler(
    ApplicationsRepository applications,
    OffersClient offers,
    IPublishEndpoint publishEndpoint,
    TimeProvider time,
    ILogger<CandidateApplicationsHandler> logger)
{
    public async Task<IResult> ListAsync(DemoCandidate candidate, CancellationToken cancellationToken)
    {
        var rows = await applications.ListForCandidateAsync(candidate.CandidateId, cancellationToken);
        return TypedResults.Ok(new CandidateApplicationListResponse
        {
            Items = rows.Select(row => new CandidateApplicationItem
            {
                Id = row.Id,
                OfferId = row.OfferId,
                Stage = row.Stage,
                SubmittedAt = row.SubmittedAt,
                UpdatedAt = row.UpdatedAt,
            }).ToList(),
        });
    }

    public async Task<IResult> SubmitAsync(
        DemoCandidate candidate, ApplicationRequest request, CancellationToken cancellationToken)
    {
        if (!ApplicationValidator.TryValidate(request, out var application, out var errors))
        {
            return ApiProblems.Validation(errors);
        }

        var offer = await offers.GetOfferAsync(application.OfferId, cancellationToken);
        if (offer is null)
        {
            return ApiProblems.NotFound("Nie znaleziono ogłoszenia.");
        }

        if (!offer.AcceptsApplications)
        {
            return ApiProblems.Conflict("Ogłoszenie nie przyjmuje już aplikacji.");
        }

        var row = await applications.InsertAsync(
            candidate.CandidateId, offer.EmployerId, application, time.GetUtcNow(), cancellationToken);

        await publishEndpoint.Publish(new ApplicationSubmitted
        {
            ApplicationId = row.Id,
            CandidateId = row.CandidateId,
            OfferId = row.OfferId,
            EmployerId = row.EmployerId,
            Source = row.Source,
            SubmittedAt = row.SubmittedAt,
        }, cancellationToken);

        logger.LogInformation(
            "Application {ApplicationId} submitted by candidate {CandidateId} for offer {OfferId} of employer {EmployerId}",
            row.Id, row.CandidateId, row.OfferId, row.EmployerId);
        return TypedResults.Created((string?)null, new SubmittedApplication
        {
            Id = row.Id,
            OfferId = row.OfferId,
            Stage = row.Stage,
            SubmittedAt = row.SubmittedAt,
        });
    }
}
