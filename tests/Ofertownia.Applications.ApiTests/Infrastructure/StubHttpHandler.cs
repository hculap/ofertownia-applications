using System.Net;

namespace Ofertownia.Applications.ApiTests.Infrastructure;

/// <summary>
/// Replaces another service in tests: answers requests by method and path. Routes that were not set up
/// return 404, exactly like a missing resource on the real service.
/// </summary>
public sealed class StubHttpHandler : HttpMessageHandler
{
    private readonly Dictionary<string, Func<HttpRequestMessage, HttpResponseMessage>> _routes = new();

    public List<HttpRequestMessage> Requests { get; } = [];

    public void On(HttpMethod method, string path, Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        _routes[$"{method} {path}"] = respond;

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        if (request.Content is not null)
        {
            // Buffered, so a route can read the body synchronously (request.Content.ReadAsStream()).
            await request.Content.LoadIntoBufferAsync(cancellationToken);
        }

        return _routes.TryGetValue($"{request.Method} {request.RequestUri!.AbsolutePath}", out var respond)
            ? respond(request)
            : new HttpResponseMessage(HttpStatusCode.NotFound);
    }
}
