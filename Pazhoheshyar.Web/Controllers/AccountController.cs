using Microsoft.AspNetCore.Mvc;
using Pazhoheshyar.Web.Middlewares;
using Pazhoheshyar.Web.Models;
using Pazhoheshyar.Web.Services;
using Pazhoheshyar.Web.ViewModels;

namespace Pazhoheshyar.Web.Controllers;

public class AccountController : Controller
{
  private readonly IAuthService _authService;
  private readonly CurrentUserContext _currentUser;

  public AccountController(IAuthService authService, CurrentUserContext currentUser)
  {
    _authService = authService;
    _currentUser = currentUser;
  }

  [HttpGet]
  public IActionResult Index(string? tab = "login", string? returnUrl = null)
  {
    if (_currentUser.IsAuthenticated)
    {
      return RedirectAfterAuth(_currentUser.Role ?? UserRole.Researcher, returnUrl);
    }

    var model = new AccountPageViewModel
    {
      ActiveTab = string.Equals(tab, "register", StringComparison.OrdinalIgnoreCase) ? "register" : "login",
      ReturnUrl = returnUrl
    };

    return View(model);
  }

  [HttpPost]
  [ValidateAntiForgeryToken]
  public IActionResult Login([Bind(Prefix = "Login")] LoginRequest login, string? returnUrl = null)
  {
    try
    {
      var user = _authService.Login(login);
      HttpContext.Session.SetInt32(UserContextMiddleware.SessionUserIdKey, user.Id);
      TempData["Success"] = $"خوش آمدید، {user.FullName}!";
      return RedirectAfterAuth(user.Role, returnUrl);
    }
    catch (AppException ex)
    {
      Response.StatusCode = ex.StatusCode;
      var model = new AccountPageViewModel
      {
        ActiveTab = "login",
        ReturnUrl = returnUrl,
        Login = new LoginRequest { Email = login.Email },
        LoginErrors = ExtractErrors(ex)
      };
      return View("Index", model);
    }
  }

  [HttpPost]
  [ValidateAntiForgeryToken]
  public IActionResult Register([Bind(Prefix = "Register")] RegisterRequest register)
  {
    try
    {
      var user = _authService.Register(register);
      HttpContext.Session.SetInt32(UserContextMiddleware.SessionUserIdKey, user.Id);
      TempData["Success"] = $"ثبت‌نام با موفقیت انجام شد. خوش آمدید، {user.FullName}!";
      return RedirectToAction("Dashboard", "Articles");
    }
    catch (AppException ex)
    {
      Response.StatusCode = ex.StatusCode;
      var model = new AccountPageViewModel
      {
        ActiveTab = "register",
        Register = new RegisterRequest
        {
          FullName = register.FullName,
          Email = register.Email
        },
        RegisterErrors = ExtractErrors(ex)
      };
      return View("Index", model);
    }
  }

  [HttpPost]
  [ValidateAntiForgeryToken]
  public IActionResult Logout()
  {
    HttpContext.Session.Remove(UserContextMiddleware.SessionUserIdKey);
    TempData["Success"] = "با موفقیت از حساب کاربری خود خارج شدید.";
    return RedirectToAction(nameof(Index));
  }

  private IActionResult RedirectAfterAuth(UserRole role, string? returnUrl)
  {
    if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
    {
      return LocalRedirect(returnUrl);
    }

    return role == UserRole.Admin
        ? RedirectToAction("Index", "Admin")
        : RedirectToAction("Dashboard", "Articles");
  }

  private static List<string> ExtractErrors(AppException ex)
      => ex.Errors.Count > 0 ? [.. ex.Errors] : [ex.Message];
}