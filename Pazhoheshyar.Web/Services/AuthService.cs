using Pazhoheshyar.Web.Data;
using Pazhoheshyar.Web.Middlewares;
using Pazhoheshyar.Web.Models;
using Pazhoheshyar.Web.Validators;
using Pazhoheshyar.Web.ViewModels;

namespace Pazhoheshyar.Web.Services;

public interface IAuthService
{
  UserSummaryDto Register(RegisterRequest request);
  UserSummaryDto Login(LoginRequest request);
  UserSummaryDto? GetUserById(int userId);
}

public static class AccessGuard
{
  public static int EnsureAuthenticated(CurrentUserContext currentUser)
  {
    if (currentUser.IsBlocked)
    {
      throw AppException.Forbidden("حساب کاربری شما توسط مدیر سیستم مسدود شده است.");
    }

    if (!currentUser.IsAuthenticated || !currentUser.UserId.HasValue)
    {
      throw AppException.Unauthorized();
    }

    return currentUser.UserId.Value;
  }

  public static int EnsureAdmin(CurrentUserContext currentUser)
  {
    var userId = EnsureAuthenticated(currentUser);
    if (!currentUser.IsAdmin)
    {
      throw AppException.Forbidden("این عملیات فقط برای مدیر سیستم (Admin) مجاز است.");
    }

    return userId;
  }
}

public class AuthService : IAuthService
{
  private readonly IJsonDataStore _store;

  public AuthService(IJsonDataStore store)
  {
    _store = store;
  }

  public UserSummaryDto Register(RegisterRequest request)
  {
    InputValidator.ValidateRegister(request);

    var normalizedEmail = InputValidator.NormalizeEmail(request.Email);
    var fullName = request.FullName.Trim();

    return _store.ExecuteWrite(db =>
    {
      var exists = db.Users.Any(u =>
              string.Equals(u.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase));

      if (exists)
      {
        throw AppException.Conflict("این ایمیل قبلاً در سامانه ثبت شده است.");
      }

      // در فاز ۳ رمز موقت مطابق داده‌های اولیه ذخیره می‌شود؛ هش‌کردن و احراز هویت واقعی در فاز ۴ انجام می‌شود.
      var user = new User
      {
        Id = JsonDataStore.NextId(db.Users.Select(u => u.Id)),
        FullName = fullName,
        Email = normalizedEmail,
        Password = request.Password,
        Role = UserRole.Researcher,
        IsActive = true,
        CreatedAt = DateTime.UtcNow
      };

      db.Users.Add(user);
      return (true, MapUser(user));
    });
  }

  public UserSummaryDto Login(LoginRequest request)
  {
    InputValidator.ValidateLogin(request);

    var normalizedEmail = InputValidator.NormalizeEmail(request.Email);

    return _store.Read(db =>
    {
      var user = db.Users.FirstOrDefault(u =>
              string.Equals(u.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase));

      if (user is null || !string.Equals(user.Password, request.Password, StringComparison.Ordinal))
      {
        throw AppException.Unauthorized("ایمیل یا رمز عبور نادرست است.");
      }

      if (!user.IsActive)
      {
        throw AppException.Forbidden("حساب کاربری شما مسدود شده است و امکان ورود وجود ندارد.");
      }

      return MapUser(user);
    });
  }

  public UserSummaryDto? GetUserById(int userId)
      => _store.Read(db =>
      {
        var user = db.Users.FirstOrDefault(u => u.Id == userId);
        return user is null ? null : MapUser(user);
      });

  private static UserSummaryDto MapUser(User user) => new()
  {
    Id = user.Id,
    FullName = user.FullName,
    Email = user.Email,
    Role = user.Role,
    IsActive = user.IsActive,
    CreatedAt = user.CreatedAt
  };
}