using Ofertownia.Applications.Api.Http;
using Ofertownia.Applications.Contracts;
using Ofertownia.Applications.FormViews;

namespace Ofertownia.Applications.Api.Handlers;

public sealed class FormViewsHandler(FormViewsRepository formViews, TimeProvider time)
{
    public async Task<IResult> RecordAsync(
        int offerId, FormViewRequest request, DemoCandidate? candidate, CancellationToken cancellationToken)
    {
        if (!Sources.IsKnown(request.Source))
        {
            return ApiProblems.Validation(ValidationErrors.For("source", Sources.UnknownMessage));
        }

        await formViews.InsertAsync(offerId, time.GetUtcNow(), request.Source!, candidate?.CandidateId, cancellationToken);
        return TypedResults.NoContent();
    }
}
