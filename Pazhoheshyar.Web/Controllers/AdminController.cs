using Microsoft.AspNetCore.Mvc;
using Pazhoheshyar.Web.Middlewares;
using Pazhoheshyar.Web.Models;
using Pazhoheshyar.Web.Services;
using Pazhoheshyar.Web.ViewModels;

namespace Pazhoheshyar.Web.Controllers;

public class AdminController : Controller
{
    private static readonly HashSet<string> ValidTabs = new(StringComparer.OrdinalIgnoreCase)
    {
        "reports", "users", "categories", "articles"
    };

    private readonly IAdminService _adminService;
    private readonly CurrentUserContext _currentUser;

    public AdminController(IAdminService adminService, CurrentUserContext currentUser)
    {
        _adminService = adminService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public IActionResult Index(string? tab = "reports")
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        var model = BuildAdminModel(NormalizeTab(tab));
        return View(model);
    }

    [HttpPost("/Admin/SetUserStatus/{id:int}")]
    [ValidateAntiForgeryToken]
    public IActionResult SetUserStatus(int id, bool isActive)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        try
        {
            var updated = _adminService.SetUserActiveStatus(id, isActive, _currentUser);
            TempData["Success"] = isActive
                ? $"حساب کاربری «{updated.FullName}» مجدداً فعال شد."
                : $"حساب کاربری «{updated.FullName}» مسدود شد و دیگر امکان ورود ندارد.";
        }
        catch (AppException ex)
        {
            if (ex.StatusCode is 401 or 403) throw;
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { tab = "users" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CreateCategory(CategoryRequest categoryForm)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        try
        {
            var created = _adminService.CreateCategory(categoryForm, _currentUser);
            TempData["Success"] = $"دسته‌بندی «{created.Title}» با موفقیت ثبت شد.";
            return RedirectToAction(nameof(Index), new { tab = "categories" });
        }
        catch (AppException ex)
        {
            if (ex.StatusCode is 401 or 403) throw;

            Response.StatusCode = ex.StatusCode;
            var model = BuildAdminModel("categories");
            model.CategoryForm = categoryForm;
            model.CategoryErrors = ExtractErrors(ex);
            return View("Index", model);
        }
    }

    [HttpPost("/Admin/UpdateCategory/{id:int}")]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateCategory(int id, CategoryRequest categoryForm)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        try
        {
            var updated = _adminService.UpdateCategory(id, categoryForm, _currentUser);
            TempData["Success"] = $"دسته‌بندی «{updated.Title}» با موفقیت ویرایش شد.";
            return RedirectToAction(nameof(Index), new { tab = "categories" });
        }
        catch (AppException ex)
        {
            if (ex.StatusCode is 401 or 403) throw;

            Response.StatusCode = ex.StatusCode;
            var model = BuildAdminModel("categories");
            model.CategoryForm = categoryForm;
            model.EditingCategoryId = id;
            model.CategoryErrors = ExtractErrors(ex);
            return View("Index", model);
        }
    }

    [HttpPost("/Admin/DeleteCategory/{id:int}")]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteCategory(int id)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        try
        {
            _adminService.DeleteCategory(id, _currentUser);
            TempData["Success"] = "دسته‌بندی مورد نظر با موفقیت حذف شد.";
        }
        catch (AppException ex)
        {
            if (ex.StatusCode is 401 or 403) throw;
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { tab = "categories" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ResetData()
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        _adminService.ResetDataToSeed(_currentUser);
        TempData["Success"] = "تمام داده‌های سامانه به حالت اولیه بازنشانی شدند.";
        return RedirectToAction(nameof(Index));
    }

    private AdminPageViewModel BuildAdminModel(string activeTab) => new()
    {
        ActiveTab = activeTab,
        Reports = _adminService.GetReports(_currentUser),
        Users = _adminService.GetAllUsers(_currentUser),
        Categories = _adminService.GetAllCategories(_currentUser),
        Articles = _adminService.GetAllArticlesForModeration(_currentUser)
    };

    private IActionResult? RedirectIfAnonymous()
    {
        if (_currentUser.IsAuthenticated || _currentUser.IsBlocked)
        {
            return null;
        }

        TempData["Warning"] = "برای دسترسی به پنل مدیریت ابتدا وارد حساب کاربری خود شوید.";
        var returnUrl = $"{Request.Path}{Request.QueryString}";
        return RedirectToAction("Index", "Account", new { returnUrl });
    }

    private static string NormalizeTab(string? tab)
        => !string.IsNullOrWhiteSpace(tab) && ValidTabs.Contains(tab)
            ? tab.ToLowerInvariant()
            : "reports";

    private static List<string> ExtractErrors(AppException ex)
        => ex.Errors.Count > 0 ? [.. ex.Errors] : [ex.Message];
}