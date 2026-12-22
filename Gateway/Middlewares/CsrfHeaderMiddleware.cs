namespace Gateway.Middlewares;

public sealed class CsrfHeaderMiddleware
{
    public const string HeaderName = "X-CSRF";
    private readonly RequestDelegate _next;

    public CsrfHeaderMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public Task InvokeAsync(HttpContext context)
    {
        if (IsStateChanging(context.Request.Method) && IsProtected(context.Request.Path))
        {
            if (!string.Equals(context.Request.Headers[HeaderName], "1", StringComparison.Ordinal))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }
        }

        return _next(context);
    }

    private static bool IsStateChanging(string method)
    {
        return HttpMethods.IsPost(method)
            || HttpMethods.IsPut(method)
            || HttpMethods.IsPatch(method)
            || HttpMethods.IsDelete(method);
    }

    private static bool IsProtected(PathString path)
    {
        return path.StartsWithSegments("/api") || path.StartsWithSegments("/bff");
    }
}
