using Microsoft.AspNetCore.Mvc;
using Pazhoheshyar.Web.Middlewares;

namespace Pazhoheshyar.Web.Controllers;

public class HomeController : Controller
{
    private readonly CurrentUserContext _currentUser;

    public HomeController(CurrentUserContext currentUser)
    {
        _currentUser = currentUser;
    }

    public IActionResult Index()
    {
        if (!_currentUser.IsAuthenticated)
        {
            return RedirectToAction("Index", "Account");
        }

        return _currentUser.IsAdmin
            ? RedirectToAction("Index", "Admin")
            : RedirectToAction("Dashboard", "Articles");
    }
}