using Pazhoheshyar.Web.Data;

namespace Pazhoheshyar.Web.Middlewares;

public class UserContextMiddleware
{
  public const string SessionUserIdKey = "CurrentUserId";
  public const string UserIdHeaderName = "X-User-Id";

  private readonly RequestDelegate _next;

  public UserContextMiddleware(RequestDelegate next)
  {
    _next = next;
  }

  public async Task InvokeAsync(
      HttpContext context,
      IJsonDataStore store,
      CurrentUserContext currentUser)
  {
    currentUser.Clear();

    // در فاز ۳ برای تست سروری (Postman / curl) هدر X-User-Id بر نشست اولویت دارد.
    // در فاز ۴ با احراز هویت واقعی (Cookie/Identity) جایگزین می‌شود.
    if (context.Request.Headers.TryGetValue(UserIdHeaderName, out var headerValues))
    {
      var rawHeader = headerValues.FirstOrDefault()?.Trim();
      if (!string.IsNullOrWhiteSpace(rawHeader) && int.TryParse(rawHeader, out var headerUserId))
      {
        var user = store.Read(db => db.Users.FirstOrDefault(u => u.Id == headerUserId));
        if (user is not null)
        {
          currentUser.SetUser(user, "Header(X-User-Id)");
        }
      }
    }
    else
    {
      var sessionUserId = context.Session.GetInt32(SessionUserIdKey);
      if (sessionUserId.HasValue)
      {
        var user = store.Read(db => db.Users.FirstOrDefault(u => u.Id == sessionUserId.Value));
        if (user is not null)
        {
          currentUser.SetUser(user, "Session");
        }
        else
        {
          context.Session.Remove(SessionUserIdKey);
        }
      }
    }

    context.Items["CurrentUser"] = currentUser;
    await _next(context);
  }
}