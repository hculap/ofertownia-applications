using Ofertownia.Applications.Api.Handlers;
using Ofertownia.Applications.Api.Http;

namespace Ofertownia.Applications.Api.Endpoints;

public static class EmployerApplicationsEndpoints
{
    public static IEndpointRouteBuilder MapEmployerApplicationsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/employer").RequireDemoEmployer();

        group.MapGet("/offers/{offerId:int}/applications",
            (int offerId, string? stage, DemoEmployer employer, EmployerApplicationsHandler handler,
                CancellationToken ct) => handler.ListForOfferAsync(employer, offerId, stage, ct));

        return app;
    }
}
