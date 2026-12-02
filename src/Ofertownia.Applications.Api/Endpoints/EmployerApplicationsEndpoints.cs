using Ofertownia.Applications.Api.Handlers;
using Ofertownia.Applications.Api.Http;
using Ofertownia.Applications.Contracts;

namespace Ofertownia.Applications.Api.Endpoints;

public static class EmployerApplicationsEndpoints
{
    public static IEndpointRouteBuilder MapEmployerApplicationsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/employer").RequireDemoEmployer();

        group.MapGet("/offers/{offerId:int}/applications",
            (int offerId, string? stage, DemoEmployer employer, EmployerApplicationsHandler handler,
                CancellationToken ct) => handler.ListForOfferAsync(employer, offerId, stage, ct));

        group.MapGet("/applications/{id:int}",
            (int id, DemoEmployer employer, EmployerApplicationsHandler handler, CancellationToken ct) =>
                handler.GetAsync(employer, id, ct));

        group.MapPost("/applications/{id:int}/viewed",
            (int id, DemoEmployer employer, EmployerApplicationsHandler handler, CancellationToken ct) =>
                handler.MarkViewedAsync(employer, id, ct));

        group.MapPut("/applications/{id:int}/stage",
            (int id, StageRequest request, DemoEmployer employer, EmployerApplicationsHandler handler,
                CancellationToken ct) => handler.ChangeStageAsync(employer, id, request, ct));

        group.MapPut("/applications/{id:int}/rating",
            (int id, RatingRequest request, DemoEmployer employer, EmployerApplicationsHandler handler,
                CancellationToken ct) => handler.RateAsync(employer, id, request, ct));

        group.MapPost("/applications/{id:int}/notes",
            (int id, NoteRequest request, DemoEmployer employer, ApplicationNotesHandler handler,
                CancellationToken ct) => handler.AddAsync(employer, id, request, ct));

        group.MapGet("/applications/{id:int}/notes",
            (int id, DemoEmployer employer, ApplicationNotesHandler handler, CancellationToken ct) =>
                handler.ListAsync(employer, id, ct));

        return app;
    }
}
