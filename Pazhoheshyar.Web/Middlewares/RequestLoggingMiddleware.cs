using System.Diagnostics;

namespace Pazhoheshyar.Web.Middlewares;

public class RequestLoggingMiddleware
{
  private readonly RequestDelegate _next;
  private readonly ILogger<RequestLoggingMiddleware> _logger;

  public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
  {
    _next = next;
    _logger = logger;
  }

  public async Task InvokeAsync(HttpContext context, CurrentUserContext currentUser)
  {
    var stopwatch = Stopwatch.StartNew();
    try
    {
      await _next(context);
    }
    finally
    {
      stopwatch.Stop();

      var path = context.Request.Path;
      var userLabel = currentUser.IsAuthenticated
          ? $"user={currentUser.UserId}({currentUser.Role})"
          : currentUser.IsBlocked
              ? $"user={currentUser.UserId}(Blocked)"
              : "user=anonymous";

      if (IsStaticAsset(path))
      {
        _logger.LogDebug(
            "STATIC {Method} {Path} -> {StatusCode} ({ElapsedMs} ms)",
            context.Request.Method,
            path,
            context.Response.StatusCode,
            stopwatch.ElapsedMilliseconds);
      }
      else
      {
        _logger.LogInformation(
            "REQ {Method} {Path}{Query} | {User} | -> {StatusCode} ({ElapsedMs} ms)",
            context.Request.Method,
            path,
            context.Request.QueryString,
            userLabel,
            context.Response.StatusCode,
            stopwatch.ElapsedMilliseconds);
      }
    }
  }

  private static bool IsStaticAsset(PathString path)
      => path.StartsWithSegments("/css")
         || path.StartsWithSegments("/js")
         || path.StartsWithSegments("/lib")
         || path.StartsWithSegments("/images")
         || path.StartsWithSegments("/favicon.ico");
}