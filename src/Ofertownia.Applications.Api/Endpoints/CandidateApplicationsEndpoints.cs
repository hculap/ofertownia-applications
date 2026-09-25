using Ofertownia.Applications.Api.Handlers;
using Ofertownia.Applications.Api.Http;
using Ofertownia.Applications.Contracts;

namespace Ofertownia.Applications.Api.Endpoints;

public static class CandidateApplicationsEndpoints
{
    public static IEndpointRouteBuilder MapCandidateApplicationsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/applications",
                (ApplicationRequest request, DemoCandidate candidate, CandidateApplicationsHandler handler,
                    CancellationToken ct) => handler.SubmitAsync(candidate, request, ct))
            .RequireDemoCandidate();

        app.MapGet("/candidate/applications",
                (DemoCandidate candidate, CandidateApplicationsHandler handler, CancellationToken ct) =>
                    handler.ListAsync(candidate, ct))
            .RequireDemoCandidate();

        return app;
    }
}
