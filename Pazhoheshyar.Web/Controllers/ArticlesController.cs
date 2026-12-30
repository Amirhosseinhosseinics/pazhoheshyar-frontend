using Microsoft.AspNetCore.Mvc;
using Pazhoheshyar.Web.Middlewares;
using Pazhoheshyar.Web.Models;
using Pazhoheshyar.Web.Services;
using Pazhoheshyar.Web.ViewModels;

namespace Pazhoheshyar.Web.Controllers;

public class ArticlesController : Controller
{
    private readonly IArticleService _articleService;
    private readonly ICollaborationService _collaborationService;
    private readonly CurrentUserContext _currentUser;

    public ArticlesController(
        IArticleService articleService,
        ICollaborationService collaborationService,
        CurrentUserContext currentUser)
    {
        _articleService = articleService;
        _collaborationService = collaborationService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public IActionResult Dashboard([FromQuery] ArticleFilterQuery filter)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        var model = BuildDashboardModel(filter);
        return View(model);
    }

    [HttpGet]
    public IActionResult SharedWithMe([FromQuery] ArticleFilterQuery filter)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        var model = new SharedArticlesPageViewModel
        {
            Articles = _articleService.GetSharedWithMe(filter, _currentUser),
            Categories = _articleService.GetCategoriesForSelection(),
            Filter = filter
        };

        return View(model);
    }

    [HttpGet("/Articles/Details/{id:int}")]
    public IActionResult Details(int id)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        var model = BuildDetailsModel(id);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ArticleFormViewModel form, IFormFile? file)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        try
        {
            await using var stream = file?.OpenReadStream();
            var request = new CreateArticleRequest
            {
                Title = form.Title,
                Authors = form.Authors,
                PublishYear = form.PublishYear ?? 0,
                CategoryId = form.CategoryId ?? 0,
                Doi = form.Doi,
                ExternalUrl = form.ExternalUrl,
                File = file is not null && stream is not null
                    ? new FileUploadPayload(file.FileName, file.Length, stream)
                    : null
            };

            var created = await _articleService.CreateArticleAsync(request, _currentUser);
            TempData["Success"] = $"مقاله «{created.Title}» با موفقیت ثبت شد.";
            return RedirectToAction(nameof(Dashboard));
        }
        catch (AppException ex)
        {
            if (ex.StatusCode is 401 or 403) throw;

            Response.StatusCode = ex.StatusCode;
            var model = BuildDashboardModel(new ArticleFilterQuery());
            model.ArticleForm = form;
            model.ModalMode = "create";
            model.OpenArticleModal = true;
            model.ModalErrors = ExtractErrors(ex);
            return View("Dashboard", model);
        }
    }

    [HttpPost("/Articles/Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ArticleFormViewModel form, IFormFile? file)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        try
        {
            await using var stream = file?.OpenReadStream();
            var request = new UpdateArticleRequest
            {
                Title = form.Title,
                Authors = form.Authors,
                PublishYear = form.PublishYear ?? 0,
                CategoryId = form.CategoryId ?? 0,
                Doi = form.Doi,
                ExternalUrl = form.ExternalUrl,
                File = file is not null && stream is not null
                    ? new FileUploadPayload(file.FileName, file.Length, stream)
                    : null
            };

            var updated = await _articleService.UpdateArticleAsync(id, request, _currentUser);
            TempData["Success"] = $"مشخصات مقاله «{updated.Title}» با موفقیت به‌روزرسانی شد.";
            return RedirectToAction(nameof(Dashboard));
        }
        catch (AppException ex)
        {
            if (ex.StatusCode is 401 or 403) throw;

            Response.StatusCode = ex.StatusCode;
            form.Id = id;
            var model = BuildDashboardModel(new ArticleFilterQuery());
            model.ArticleForm = form;
            model.ModalMode = "edit";
            model.OpenArticleModal = true;
            model.ModalErrors = ExtractErrors(ex);
            return View("Dashboard", model);
        }
    }

    [HttpPost("/Articles/UpdateStatus/{id:int}")]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateStatus(int id, ReadingStatus status, string? returnUrl = null)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        try
        {
            _articleService.UpdateOwnerReadingStatus(id, status, _currentUser);
            TempData["Success"] = $"وضعیت مطالعه به «{status.ToPersianLabel()}» تغییر یافت.";
        }
        catch (AppException ex)
        {
            if (ex.StatusCode is 401 or 403) throw;
            TempData["Error"] = ex.Message;
        }

        return RedirectBack(returnUrl, nameof(Dashboard));
    }

    [HttpPost("/Articles/UpdateSharedStatus/{id:int}")]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateSharedStatus(int id, ReadingStatus status, string? returnUrl = null)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        try
        {
            _collaborationService.UpdateRecipientReadingStatus(id, status, _currentUser);
            TempData["Success"] = $"وضعیت مطالعه شما به «{status.ToPersianLabel()}» تغییر یافت.";
        }
        catch (AppException ex)
        {
            if (ex.StatusCode is 401 or 403) throw;
            TempData["Error"] = ex.Message;
        }

        return RedirectBack(returnUrl, nameof(SharedWithMe));
    }

    [HttpPost("/Articles/SaveSummary/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSummary(
        int id,
        SaveSummaryRequest summaryForm,
        IFormFile? attachment)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        try
        {
            await using var stream = attachment?.OpenReadStream();
            summaryForm.Attachment = attachment is not null && stream is not null
                ? new FileUploadPayload(attachment.FileName, attachment.Length, stream)
                : null;

            await _articleService.SaveSummaryAsync(id, summaryForm, _currentUser);
            TempData["Success"] = "خلاصه علمی و ضمیمه آن با موفقیت ذخیره شد.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (AppException ex)
        {
            if (ex.StatusCode is 401 or 403) throw;

            Response.StatusCode = ex.StatusCode;
            var model = BuildDetailsModel(id);
            model.SummaryForm = new SaveSummaryRequest
            {
                Content = summaryForm.Content,
                RemoveAttachment = summaryForm.RemoveAttachment
            };
            model.SummaryErrors = ExtractErrors(ex);
            return View("Details", model);
        }
    }

    [HttpPost("/Articles/Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id, string? returnUrl = null)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        try
        {
            _articleService.DeleteArticle(id, _currentUser);
            TempData["Success"] = "مقاله به همراه خلاصه، اشتراک‌ها، یادداشت‌های شخصی و نظرات آن با موفقیت حذف شد.";
        }
        catch (AppException ex)
        {
            if (ex.StatusCode is 401 or 403) throw;
            TempData["Error"] = ex.Message;
        }

        return RedirectBack(returnUrl, nameof(Dashboard));
    }

    [HttpGet("/Articles/DownloadFile/{id:int}")]
    public IActionResult DownloadFile(int id)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        var download = _articleService.GetArticleFileForDownload(id, _currentUser);
        return PhysicalFile(download.PhysicalPath, download.ContentType, download.DownloadFileName);
    }

    [HttpGet("/Articles/DownloadAttachment/{id:int}")]
    public IActionResult DownloadAttachment(int id)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        var download = _articleService.GetSummaryAttachmentForDownload(id, _currentUser);
        return PhysicalFile(download.PhysicalPath, download.ContentType, download.DownloadFileName);
    }

    [HttpPost("/Articles/Share/{id:int}")]
    [ValidateAntiForgeryToken]
    public IActionResult Share(int id, ShareArticleRequest shareForm)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        try
        {
            _collaborationService.ShareArticle(id, shareForm, _currentUser);
            TempData["Success"] = $"مقاله با موفقیت با «{shareForm.RecipientEmail}» به اشتراک گذاشته شد.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (AppException ex)
        {
            if (ex.StatusCode is 401 or 403) throw;

            Response.StatusCode = ex.StatusCode;
            var model = BuildDetailsModel(id);
            model.ShareForm = shareForm;
            model.ShareErrors = ExtractErrors(ex);
            return View("Details", model);
        }
    }

    [HttpPost("/Articles/RevokeShare/{id:int}")]
    [ValidateAntiForgeryToken]
    public IActionResult RevokeShare(int id, int recipientId)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        try
        {
            _collaborationService.RevokeShare(id, recipientId, _currentUser);
            TempData["Success"] = "اشتراک لغو شد و یادداشت‌های شخصی گیرنده حذف شدند؛ نظرات قبلی او حفظ می‌ماند.";
        }
        catch (AppException ex)
        {
            if (ex.StatusCode is 401 or 403) throw;
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/Articles/AddNote/{id:int}")]
    [ValidateAntiForgeryToken]
    public IActionResult AddNote(int id, NoteRequest noteForm)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        try
        {
            _collaborationService.AddNote(id, noteForm, _currentUser);
            TempData["Success"] = "یادداشت شخصی محرمانه شما ذخیره شد.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (AppException ex)
        {
            if (ex.StatusCode is 401 or 403) throw;

            Response.StatusCode = ex.StatusCode;
            var model = BuildDetailsModel(id);
            model.NoteForm = noteForm;
            model.NoteErrors = ExtractErrors(ex);
            return View("Details", model);
        }
    }

    [HttpPost("/Articles/UpdateNote/{noteId:int}")]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateNote(int noteId, int articleId, NoteRequest noteForm)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        try
        {
            _collaborationService.UpdateNote(noteId, noteForm, _currentUser);
            TempData["Success"] = "یادداشت شخصی ویرایش شد.";
        }
        catch (AppException ex)
        {
            if (ex.StatusCode is 401 or 403) throw;
            TempData["Error"] = string.Join(" | ", ExtractErrors(ex));
        }

        return RedirectToAction(nameof(Details), new { id = articleId });
    }

    [HttpPost("/Articles/DeleteNote/{noteId:int}")]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteNote(int noteId, int articleId)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        try
        {
            _collaborationService.DeleteNote(noteId, _currentUser);
            TempData["Success"] = "یادداشت شخصی حذف شد.";
        }
        catch (AppException ex)
        {
            if (ex.StatusCode is 401 or 403) throw;
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id = articleId });
    }

    [HttpPost("/Articles/AddComment/{id:int}")]
    [ValidateAntiForgeryToken]
    public IActionResult AddComment(int id, CommentRequest commentForm)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        try
        {
            _collaborationService.AddComment(id, commentForm, _currentUser);
            TempData["Success"] = "نظر شما با موفقیت ثبت شد.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (AppException ex)
        {
            if (ex.StatusCode is 401 or 403) throw;

            Response.StatusCode = ex.StatusCode;
            var model = BuildDetailsModel(id);
            model.CommentForm = commentForm;
            model.CommentErrors = ExtractErrors(ex);
            return View("Details", model);
        }
    }

    [HttpPost("/Articles/UpdateComment/{commentId:int}")]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateComment(int commentId, int articleId, CommentRequest commentForm)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        try
        {
            _collaborationService.UpdateComment(commentId, commentForm, _currentUser);
            TempData["Success"] = "نظر شما با موفقیت ویرایش شد.";
        }
        catch (AppException ex)
        {
            if (ex.StatusCode is 401 or 403) throw;
            TempData["Error"] = string.Join(" | ", ExtractErrors(ex));
        }

        return RedirectToAction(nameof(Details), new { id = articleId });
    }

    [HttpPost("/Articles/DeleteComment/{commentId:int}")]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteComment(int commentId, int articleId)
    {
        if (RedirectIfAnonymous() is { } redirect) return redirect;

        try
        {
            _collaborationService.DeleteComment(commentId, _currentUser);
            TempData["Success"] = "نظر حذف شد.";
        }
        catch (AppException ex)
        {
            if (ex.StatusCode is 401 or 403) throw;
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id = articleId });
    }

    private DashboardPageViewModel BuildDashboardModel(ArticleFilterQuery filter) => new()
    {
        Stats = _articleService.GetMyStats(_currentUser),
        Articles = _articleService.GetMyArticles(filter, _currentUser),
        Categories = _articleService.GetCategoriesForSelection(),
        Filter = filter
    };

    private ArticleDetailsPageViewModel BuildDetailsModel(int articleId)
    {
        var details = _articleService.GetArticleDetails(articleId, _currentUser);
        return new ArticleDetailsPageViewModel
        {
            Details = details,
            SummaryForm = new SaveSummaryRequest
            {
                Content = details.Summary?.Content ?? string.Empty
            }
        };
    }

    private IActionResult? RedirectIfAnonymous()
    {
        if (_currentUser.IsAuthenticated || _currentUser.IsBlocked)
        {
            return null;
        }

        TempData["Warning"] = "برای مشاهده این صفحه ابتدا وارد حساب کاربری خود شوید.";
        var returnUrl = $"{Request.Path}{Request.QueryString}";
        return RedirectToAction("Index", "Account", new { returnUrl });
    }

    private IActionResult RedirectBack(string? returnUrl, string defaultAction)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction(defaultAction);
    }

    private static List<string> ExtractErrors(AppException ex)
        => ex.Errors.Count > 0 ? [.. ex.Errors] : [ex.Message];
}