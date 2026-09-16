using Ofertownia.Applications.Api.Handlers;
using Ofertownia.Applications.Api.Http;
using Ofertownia.Applications.Contracts;

namespace Ofertownia.Applications.Api.Endpoints;

public static class FormViewsEndpoints
{
    public static IEndpointRouteBuilder MapFormViewsEndpoints(this IEndpointRouteBuilder app)
    {
        // The candidate header is optional here: an anonymous visitor can open the form too.
        app.MapPost("/offers/{offerId:int}/form-views",
            (int offerId, FormViewRequest request, DemoCandidate? candidate, FormViewsHandler handler,
                CancellationToken ct) => handler.RecordAsync(offerId, request, candidate, ct));

        return app;
    }
}
