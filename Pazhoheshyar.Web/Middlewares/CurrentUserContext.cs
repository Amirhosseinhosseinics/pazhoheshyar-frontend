using Pazhoheshyar.Web.Models;

namespace Pazhoheshyar.Web.Middlewares;

public class CurrentUserContext
{
  public int? UserId { get; private set; }
  public string? FullName { get; private set; }
  public string? Email { get; private set; }
  public UserRole? Role { get; private set; }
  public bool IsActive { get; private set; }
  public bool IsAuthenticated { get; private set; }
  public bool IsBlocked { get; private set; }
  public string AuthSource { get; private set; } = "Anonymous";

  public bool IsAdmin => IsAuthenticated && Role == UserRole.Admin;

  public void SetUser(User user, string source)
  {
    UserId = user.Id;
    FullName = user.FullName;
    Email = user.Email;
    Role = user.Role;
    IsActive = user.IsActive;
    IsAuthenticated = user.IsActive;
    IsBlocked = !user.IsActive;
    AuthSource = source;
  }

  public void Clear()
  {
    UserId = null;
    FullName = null;
    Email = null;
    Role = null;
    IsActive = false;
    IsAuthenticated = false;
    IsBlocked = false;
    AuthSource = "Anonymous";
  }
}