using System.Net;
using System.Net.Security;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.FileProviders;
using Yarp.ReverseProxy.Forwarder;

namespace Gateway.Yarp;

public sealed class ShellDevForwarderClient : IDisposable
{
    public const string Destination = "https://localhost:5173/";
    public const string RemoteDestination = "https://localhost:5174/";

    public ShellDevForwarderClient()
    {
        var handler = new SocketsHttpHandler
        {
            UseProxy = false,
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.None,
            EnableMultipleHttp2Connections = true,
            SslOptions = new SslClientAuthenticationOptions
            {
                RemoteCertificateValidationCallback = static (_, _, _, _) => true
            }
        };
        Invoker = new HttpMessageInvoker(handler);
    }

    public HttpMessageInvoker Invoker { get; }

    public void Dispose()
    {
        Invoker.Dispose();
    }
}

public sealed class ShellDevTransformer : HttpTransformer
{
    public override async ValueTask TransformRequestAsync(
        HttpContext httpContext,
        HttpRequestMessage proxyRequest,
        string destinationPrefix,
        CancellationToken cancellationToken)
    {
        await base.TransformRequestAsync(httpContext, proxyRequest, destinationPrefix, cancellationToken);
        proxyRequest.Headers.Host = "localhost:5173";
    }
}

public sealed class RemoteDevTransformer : HttpTransformer
{
    public override async ValueTask TransformRequestAsync(
        HttpContext httpContext,
        HttpRequestMessage proxyRequest,
        string destinationPrefix,
        CancellationToken cancellationToken)
    {
        await base.TransformRequestAsync(httpContext, proxyRequest, destinationPrefix, cancellationToken);
        proxyRequest.Headers.Host = "localhost:5174";
    }
}

public static class ShellDevProxy
{
    public static string ShellDist(IWebHostEnvironment environment)
    {
        return Path.GetFullPath(Path.Combine(environment.ContentRootPath, "..", "platform.client", "dist"));
    }

    public static string RemoteDist(IWebHostEnvironment environment)
    {
        return Path.GetFullPath(Path.Combine(environment.ContentRootPath, "..", "rupeewise.client", "dist"));
    }

    private static async Task<bool> ServeWebRootFile(HttpContext context, string webRoot, PathString path)
    {
        var relative = path.Value?.TrimStart('/') ?? "";
        if (relative.Length == 0 || relative.Contains("..", StringComparison.Ordinal))
        {
            return false;
        }

        var root = Path.GetFullPath(webRoot);
        var rootPrefix = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
        var file = Path.GetFullPath(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
        if (!file.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase) || !File.Exists(file))
        {
            return false;
        }

        context.Response.ContentType = Path.GetExtension(file).ToLowerInvariant() switch
        {
            ".js" => "text/javascript",
            ".css" => "text/css",
            ".html" => "text/html",
            ".svg" => "image/svg+xml",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => "application/octet-stream"
        };
        await context.Response.SendFileAsync(file);
        return true;
    }

    public static void MapShell(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.Map("/remotes/rupeewise/{**path}", async (HttpContext context, IHttpForwarder forwarder, ShellDevForwarderClient client) =>
            {
                await forwarder.SendAsync(
                    context,
                    ShellDevForwarderClient.RemoteDestination,
                    client.Invoker,
                    new ForwarderRequestConfig(),
                    new RemoteDevTransformer());
            }).AllowAnonymous();

            // MapFallback uses the nonfile constraint, so main.tsx and other Vite files never reach the dev server.
            var proxy = app.Map("/{**path}", async (HttpContext context, IHttpForwarder forwarder, ShellDevForwarderClient client) =>
            {
                var path = context.Request.Path;
                var webRoot = context.RequestServices.GetRequiredService<IWebHostEnvironment>().WebRootPath;
                if (!string.IsNullOrEmpty(webRoot) && await ServeWebRootFile(context, webRoot, path))
                {
                    return;
                }

                if (path.StartsWithSegments("/api")
                    || path.StartsWithSegments("/bff")
                    || path.StartsWithSegments("/admin.html")
                    || path.StartsWithSegments("/swagger")
                    || path.StartsWithSegments("/health")
                    || path.StartsWithSegments("/ready")
                    || path.StartsWithSegments("/metrics")
                    || path.StartsWithSegments("/signin-oidc")
                    || path.StartsWithSegments("/signout-callback-oidc"))
                {
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;
                }

                await forwarder.SendAsync(
                    context,
                    ShellDevForwarderClient.Destination,
                    client.Invoker,
                    new ForwarderRequestConfig(),
                    new ShellDevTransformer());
            });
            proxy.AllowAnonymous();
            proxy.Add(builder =>
            {
                if (builder is RouteEndpointBuilder route)
                {
                    route.Order = int.MaxValue;
                }
            });
            return;
        }

        var dist = ShellDist(app.Environment);
        if (!Directory.Exists(dist))
        {
            app.MapFallback(() => Results.Text("Shell build was not found.", statusCode: StatusCodes.Status404NotFound))
                .AllowAnonymous();
            return;
        }

        app.Map("/remotes/rupeewise/{**path}", () => Results.NotFound()).AllowAnonymous();
        app.MapFallbackToFile("index.html", new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(dist)
        }).AllowAnonymous();
    }
}
