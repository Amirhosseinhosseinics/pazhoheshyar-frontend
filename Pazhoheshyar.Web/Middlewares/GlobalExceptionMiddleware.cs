using System.Net;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Pazhoheshyar.Web.Models;

namespace Pazhoheshyar.Web.Middlewares;

public class GlobalExceptionMiddleware
{
  private static readonly JsonSerializerOptions JsonOptions = new()
  {
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    Encoder = JavaScriptEncoder.Create(
          UnicodeRanges.BasicLatin,
          UnicodeRanges.Latin1Supplement,
          UnicodeRanges.Arabic,
          UnicodeRanges.GeneralPunctuation)
  };

  private readonly RequestDelegate _next;
  private readonly ILogger<GlobalExceptionMiddleware> _logger;

  public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
  {
    _next = next;
    _logger = logger;
  }

  public async Task InvokeAsync(HttpContext context)
  {
    try
    {
      await _next(context);

      // تبدیل پاسخ‌های خطای خالی (مثل مسیر ناموجود 404) به قالب یکپارچه
      if (!context.Response.HasStarted
          && context.Response.StatusCode >= 400
          && string.IsNullOrEmpty(context.Response.ContentType))
      {
        var statusCode = context.Response.StatusCode;
        var message = GetDefaultStatusMessage(statusCode);
        await WriteErrorResponseAsync(context, statusCode, message, []);
      }
    }
    catch (AppException ex)
    {
      if (context.Response.HasStarted)
      {
        throw;
      }

      _logger.LogWarning(
          "Business/HTTP exception {StatusCode} on {Method} {Path}: {Message}",
          ex.StatusCode,
          context.Request.Method,
          context.Request.Path,
          ex.Message);

      await WriteErrorResponseAsync(context, ex.StatusCode, ex.Message, ex.Errors);
    }
    catch (Exception ex)
    {
      if (context.Response.HasStarted)
      {
        throw;
      }

      // جزئیات کامل خطا فقط در لاگ سرور ثبت می‌شود و به کاربر نمایش داده نمی‌شود
      _logger.LogError(
          ex,
          "Unhandled exception on {Method} {Path} (TraceId: {TraceId})",
          context.Request.Method,
          context.Request.Path,
          context.TraceIdentifier);

      await WriteErrorResponseAsync(
          context,
          StatusCodes.Status500InternalServerError,
          "خطای داخلی سرور رخ داد. لطفاً دوباره تلاش کنید.",
          []);
    }
  }

  private static async Task WriteErrorResponseAsync(
      HttpContext context,
      int statusCode,
      string message,
      IReadOnlyList<string> errors)
  {
    context.Response.Clear();
    context.Response.StatusCode = statusCode;

    if (IsJsonRequest(context.Request))
    {
      context.Response.ContentType = "application/json; charset=utf-8";
      var payload = new
      {
        success = false,
        statusCode,
        message,
        errors,
        traceId = context.TraceIdentifier
      };

      await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
      return;
    }

    context.Response.ContentType = "text/html; charset=utf-8";
    var encodedMessage = WebUtility.HtmlEncode(message);
    var encodedTraceId = WebUtility.HtmlEncode(context.TraceIdentifier);
    var errorListHtml = errors.Count > 0
        ? "<ul class=\"error-list\">"
          + string.Join(string.Empty, errors.Select(e => $"<li>{WebUtility.HtmlEncode(e)}</li>"))
          + "</ul>"
        : string.Empty;

    var html = $$"""
            <!DOCTYPE html>
            <html lang="fa" dir="rtl">
            <head>
              <meta charset="utf-8" />
              <meta name="viewport" content="width=device-width, initial-scale=1.0" />
              <title>خطای {{statusCode}} | پژوهشیار</title>
              <style>
                body {
                  font-family: Vazirmatn, Tahoma, sans-serif;
                  background-color: #f8fafc;
                  color: #1e293b;
                  display: flex;
                  align-items: center;
                  justify-content: center;
                  min-height: 100vh;
                  margin: 0;
                  padding: 1rem;
                }
                .error-card {
                  background: #ffffff;
                  border: 1px solid #e2e8f0;
                  border-top: 4px solid #dc2626;
                  border-radius: 1rem;
                  box-shadow: 0 10px 25px rgba(15, 23, 42, 0.08);
                  max-width: 520px;
                  width: 100%;
                  padding: 2rem;
                  text-align: center;
                }
                .status-badge {
                  display: inline-block;
                  background: #fee2e2;
                  color: #b91c1c;
                  font-weight: 700;
                  font-size: 1.25rem;
                  padding: 0.35rem 1rem;
                  border-radius: 999px;
                  margin-bottom: 1rem;
                }
                h1 { font-size: 1.25rem; margin: 0 0 0.75rem; }
                .error-list {
                  text-align: right;
                  background: #fef2f2;
                  border-radius: 0.5rem;
                  padding: 0.75rem 1.75rem;
                  margin: 1rem 0;
                  color: #991b1b;
                  font-size: 0.9rem;
                }
                .trace { color: #64748b; font-size: 0.8rem; margin-top: 1.25rem; direction: ltr; }
                .btn-home {
                  display: inline-block;
                  margin-top: 1.25rem;
                  background: #1e40af;
                  color: #ffffff;
                  text-decoration: none;
                  padding: 0.6rem 1.4rem;
                  border-radius: 0.5rem;
                  font-size: 0.95rem;
                }
              </style>
            </head>
            <body>
              <div class="error-card">
                <div class="status-badge">HTTP {{statusCode}}</div>
                <h1>{{encodedMessage}}</h1>
                {{errorListHtml}}
                <a class="btn-home" href="/">بازگشت به صفحه اصلی</a>
                <div class="trace">Trace ID: {{encodedTraceId}}</div>
              </div>
            </body>
            </html>
            """;

    await context.Response.WriteAsync(html);
  }

  private static bool IsJsonRequest(HttpRequest request)
  {
    if (request.Path.StartsWithSegments("/api"))
    {
      return true;
    }

    if (request.Headers.Accept.Any(a => a?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true))
    {
      return true;
    }

    return string.Equals(request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
  }

  private static string GetDefaultStatusMessage(int statusCode) => statusCode switch
  {
    400 => "درخواست ارسالی نامعتبر است.",
    401 => "برای دسترسی به این بخش ابتدا وارد حساب کاربری شوید.",
    403 => "شما مجوز دسترسی به این صفحه یا منبع را ندارید.",
    404 => "صفحه یا منبع مورد نظر یافت نشد.",
    405 => "متد HTTP استفاده‌شده برای این مسیر مجاز نیست.",
    409 => "تعارض در ثبت یا به‌روزرسانی اطلاعات رخ داده است.",
    _ => "خطایی در پردازش درخواست رخ داد."
  };
}