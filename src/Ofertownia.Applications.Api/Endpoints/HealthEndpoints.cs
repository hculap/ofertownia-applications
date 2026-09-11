using Ofertownia.Applications.Api.Handlers;

namespace Ofertownia.Applications.Api.Endpoints;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", (HealthHandler handler, CancellationToken ct) => handler.CheckAsync(ct));
        return app;
    }
}
