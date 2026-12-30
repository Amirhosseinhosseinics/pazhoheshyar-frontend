using Pazhoheshyar.Web.Data;
using Pazhoheshyar.Web.Middlewares;
using Pazhoheshyar.Web.Models;
using Pazhoheshyar.Web.Validators;
using Pazhoheshyar.Web.ViewModels;

namespace Pazhoheshyar.Web.Services;

public interface IArticleService
{
    PagedResult<ArticleListItemDto> GetMyArticles(ArticleFilterQuery query, CurrentUserContext currentUser);
    DashboardStatsDto GetMyStats(CurrentUserContext currentUser);
    PagedResult<ArticleListItemDto> GetSharedWithMe(ArticleFilterQuery query, CurrentUserContext currentUser);
    ArticleDetailsDto GetArticleDetails(int articleId, CurrentUserContext currentUser);
    Task<Article> CreateArticleAsync(CreateArticleRequest request, CurrentUserContext currentUser);
    Task<Article> UpdateArticleAsync(int articleId, UpdateArticleRequest request, CurrentUserContext currentUser);
    Article UpdateOwnerReadingStatus(int articleId, ReadingStatus newStatus, CurrentUserContext currentUser);
    Task<Summary> SaveSummaryAsync(int articleId, SaveSummaryRequest request, CurrentUserContext currentUser);
    void DeleteArticle(int articleId, CurrentUserContext currentUser);
    StoredFileDownload GetArticleFileForDownload(int articleId, CurrentUserContext currentUser);
    StoredFileDownload GetSummaryAttachmentForDownload(int articleId, CurrentUserContext currentUser);
    IReadOnlyList<CategorySummaryDto> GetCategoriesForSelection();
}

public class ArticleService : IArticleService
{
    private static readonly Dictionary<ReadingStatus, ReadingStatus[]> AllowedStatusTransitions = new()
    {
        [ReadingStatus.ToRead] = [ReadingStatus.ToRead, ReadingStatus.Reading, ReadingStatus.Completed],
        [ReadingStatus.Reading] = [ReadingStatus.ToRead, ReadingStatus.Reading, ReadingStatus.Completed],
        [ReadingStatus.Completed] = [ReadingStatus.ToRead, ReadingStatus.Reading, ReadingStatus.Completed]
    };

    private readonly IJsonDataStore _store;
    private readonly string _appDataDir;
    private readonly string _uploadsRoot;

    public ArticleService(IJsonDataStore store, IWebHostEnvironment env)
    {
        _store = store;
        _appDataDir = Path.Combine(env.ContentRootPath, "App_Data");
        _uploadsRoot = Path.Combine(_appDataDir, "uploads");
    }

    public PagedResult<ArticleListItemDto> GetMyArticles(ArticleFilterQuery query, CurrentUserContext currentUser)
    {
        var userId = AccessGuard.EnsureAuthenticated(currentUser);
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);

        return _store.Read(db =>
        {
            var items = db.Articles
                .Where(a => a.OwnerUserId == userId)
                .Select(a => MapArticleItem(db, a, a.OwnerReadingStatus, null));

            items = ApplyFilters(db, items, query);

            var ordered = items
                .OrderByDescending(i => i.CreatedAt)
                .ThenByDescending(i => i.Id)
                .ToList();

            return new PagedResult<ArticleListItemDto>
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = ordered.Count,
                Items = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList()
            };
        });
    }

    public DashboardStatsDto GetMyStats(CurrentUserContext currentUser)
    {
        var userId = AccessGuard.EnsureAuthenticated(currentUser);

        return _store.Read(db =>
        {
            var myArticles = db.Articles.Where(a => a.OwnerUserId == userId).ToList();
            return new DashboardStatsDto
            {
                TotalArticles = myArticles.Count,
                ToReadCount = myArticles.Count(a => a.OwnerReadingStatus == ReadingStatus.ToRead),
                ReadingCount = myArticles.Count(a => a.OwnerReadingStatus == ReadingStatus.Reading),
                CompletedCount = myArticles.Count(a => a.OwnerReadingStatus == ReadingStatus.Completed),
                SharedWithMeCount = db.ArticleShares.Count(s => s.RecipientId == userId)
            };
        });
    }

    public PagedResult<ArticleListItemDto> GetSharedWithMe(ArticleFilterQuery query, CurrentUserContext currentUser)
    {
        var userId = AccessGuard.EnsureAuthenticated(currentUser);
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);

        return _store.Read(db =>
        {
            var articleMap = db.Articles.ToDictionary(a => a.Id);

            var items = db.ArticleShares
                .Where(s => s.RecipientId == userId && articleMap.ContainsKey(s.ArticleId))
                .Select(s => MapArticleItem(db, articleMap[s.ArticleId], s.RecipientReadingStatus, s.SharedAt));

            items = ApplyFilters(db, items, query);

            var ordered = items
                .OrderByDescending(i => i.SharedAt)
                .ThenByDescending(i => i.Id)
                .ToList();

            return new PagedResult<ArticleListItemDto>
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = ordered.Count,
                Items = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList()
            };
        });
    }

    public ArticleDetailsDto GetArticleDetails(int articleId, CurrentUserContext currentUser)
    {
        var userId = AccessGuard.EnsureAuthenticated(currentUser);

        return _store.Read(db =>
        {
            var article = db.Articles.FirstOrDefault(a => a.Id == articleId)
                ?? throw AppException.NotFound("مقاله مورد نظر یافت نشد.");

            var isOwner = article.OwnerUserId == userId;
            var myShare = db.ArticleShares.FirstOrDefault(s => s.ArticleId == articleId && s.RecipientId == userId);
            var isRecipient = myShare is not null;
            var isAdminViewer = currentUser.IsAdmin && !isOwner && !isRecipient;

            if (!isOwner && !isRecipient && !currentUser.IsAdmin)
            {
                throw AppException.Forbidden("شما مجوز دسترسی یا مشاهده این مقاله خصوصی را ندارید.");
            }

            var userMap = db.Users.ToDictionary(u => u.Id);
            var categoryTitle = db.Categories.FirstOrDefault(c => c.Id == article.CategoryId)?.Title ?? "نامشخص";
            var summary = db.Summaries.FirstOrDefault(s => s.ArticleId == articleId);

            var canViewPrivateNotes = isOwner || isRecipient;
            var myNotes = canViewPrivateNotes
                ? db.PersonalNotes
                    .Where(n => n.ArticleId == articleId && n.UserId == userId)
                    .OrderByDescending(n => n.UpdatedAt)
                    .ToList()
                : [];

            var shares = (isOwner || currentUser.IsAdmin)
                ? db.ArticleShares
                    .Where(s => s.ArticleId == articleId)
                    .OrderByDescending(s => s.SharedAt)
                    .Select(s =>
                    {
                        userMap.TryGetValue(s.RecipientId, out var recipient);
                        return new ArticleShareItemDto
                        {
                            Id = s.Id,
                            ArticleId = s.ArticleId,
                            RecipientId = s.RecipientId,
                            RecipientName = recipient?.FullName ?? "کاربر حذف‌شده",
                            RecipientEmail = recipient?.Email ?? "-",
                            RecipientReadingStatus = s.RecipientReadingStatus,
                            SharedAt = s.SharedAt
                        };
                    })
                    .ToList()
                : [];

            var comments = db.Comments
                .Where(c => c.ArticleId == articleId)
                .OrderByDescending(c => c.CreatedAt)
                .Select(c =>
                {
                    userMap.TryGetValue(c.UserId, out var author);
                    return new CommentItemDto
                    {
                        Id = c.Id,
                        ArticleId = c.ArticleId,
                        UserId = c.UserId,
                        AuthorName = author?.FullName ?? "کاربر",
                        AuthorRole = author?.Role ?? UserRole.Researcher,
                        CommentText = c.CommentText,
                        TargetSection = c.TargetSection,
                        CreatedAt = c.CreatedAt,
                        CanEdit = c.UserId == userId,
                        CanDelete = c.UserId == userId || isOwner || currentUser.IsAdmin
                    };
                })
                .ToList();

            var ownerName = userMap.TryGetValue(article.OwnerUserId, out var owner) ? owner.FullName : "نامشخص";

            return new ArticleDetailsDto
            {
                Article = article,
                OwnerName = ownerName,
                CategoryTitle = categoryTitle,
                Summary = summary,
                CurrentUserReadingStatus = isRecipient ? myShare!.RecipientReadingStatus : article.OwnerReadingStatus,
                IsOwner = isOwner,
                IsRecipient = isRecipient,
                IsAdminViewer = isAdminViewer,
                CanEditArticle = isOwner,
                CanDeleteArticle = isOwner || currentUser.IsAdmin,
                CanEditSummary = isOwner,
                CanManageShares = isOwner,
                CanViewPrivateNotes = canViewPrivateNotes,
                CanAddComment = isOwner || isRecipient,
                IsExternalLink = IsExternalUrl(article.FilePathOrUrl),
                Shares = shares,
                MyPrivateNotes = myNotes,
                Comments = comments
            };
        });
    }

    public async Task<Article> CreateArticleAsync(CreateArticleRequest request, CurrentUserContext currentUser)
    {
        var userId = AccessGuard.EnsureAuthenticated(currentUser);
        InputValidator.ValidateArticleCreate(request);

        var normalizedDoi = InputValidator.NormalizeDoi(request.Doi);

        _store.Read(db =>
        {
            if (!db.Categories.Any(c => c.Id == request.CategoryId))
            {
                throw AppException.NotFound("دسته‌بندی انتخاب‌شده در سامانه یافت نشد.");
            }

            if (normalizedDoi is not null && db.Articles.Any(a =>
                    a.OwnerUserId == userId
                    && string.Equals(a.Doi, normalizedDoi, StringComparison.OrdinalIgnoreCase)))
            {
                throw AppException.Conflict("مقاله‌ای با این شناسه DOI قبلاً در کتابخانه شما ثبت شده است.");
            }

            return true;
        });

        string? savedRelativePath = null;
        string? safeOriginalName = null;
        long fileSize = 0;

        if (request.File is not null)
        {
            (savedRelativePath, safeOriginalName, fileSize) = await SaveUploadedFileAsync(request.File, "articles");
        }

        try
        {
            return _store.ExecuteWrite(db =>
            {
                if (!db.Categories.Any(c => c.Id == request.CategoryId))
                {
                    throw AppException.NotFound("دسته‌بندی انتخاب‌شده در سامانه یافت نشد.");
                }

                if (normalizedDoi is not null && db.Articles.Any(a =>
                        a.OwnerUserId == userId
                        && string.Equals(a.Doi, normalizedDoi, StringComparison.OrdinalIgnoreCase)))
                {
                    throw AppException.Conflict("مقاله‌ای با این شناسه DOI قبلاً در کتابخانه شما ثبت شده است.");
                }

                var article = new Article
                {
                    Id = JsonDataStore.NextId(db.Articles.Select(a => a.Id)),
                    OwnerUserId = userId,
                    CategoryId = request.CategoryId,
                    Title = request.Title.Trim(),
                    Authors = request.Authors.Trim(),
                    PublishYear = request.PublishYear,
                    Doi = normalizedDoi,
                    FilePathOrUrl = savedRelativePath ?? request.ExternalUrl!.Trim(),
                    FileName = safeOriginalName,
                    FileSizeBytes = fileSize,
                    OwnerReadingStatus = ReadingStatus.ToRead,
                    CreatedAt = DateTime.UtcNow
                };

                db.Articles.Add(article);
                return (true, article);
            });
        }
        catch
        {
            DeleteStoredFileIfExists(savedRelativePath);
            throw;
        }
    }

    public async Task<Article> UpdateArticleAsync(int articleId, UpdateArticleRequest request, CurrentUserContext currentUser)
    {
        var userId = AccessGuard.EnsureAuthenticated(currentUser);

        var (existingHasStoredFile, oldRelativePath) = _store.Read(db =>
        {
            var art = db.Articles.FirstOrDefault(a => a.Id == articleId)
                ?? throw AppException.NotFound("مقاله مورد نظر یافت نشد.");

            if (art.OwnerUserId != userId)
            {
                throw AppException.Forbidden("فقط صاحب مقاله مجاز به ویرایش مشخصات آن است.");
            }

            return (!IsExternalUrl(art.FilePathOrUrl), art.FilePathOrUrl);
        });

        InputValidator.ValidateArticleUpdate(request, existingHasStoredFile);

        var normalizedDoi = InputValidator.NormalizeDoi(request.Doi);
        string? newSavedPath = null;
        string? newSafeName = null;
        long newFileSize = 0;

        if (request.File is not null)
        {
            (newSavedPath, newSafeName, newFileSize) = await SaveUploadedFileAsync(request.File, "articles");
        }

        string? fileToDeleteAfterSave = null;

        try
        {
            var updated = _store.ExecuteWrite(db =>
            {
                var article = db.Articles.FirstOrDefault(a => a.Id == articleId)
                    ?? throw AppException.NotFound("مقاله مورد نظر یافت نشد.");

                if (article.OwnerUserId != userId)
                {
                    throw AppException.Forbidden("فقط صاحب مقاله مجاز به ویرایش مشخصات آن است.");
                }

                if (!db.Categories.Any(c => c.Id == request.CategoryId))
                {
                    throw AppException.NotFound("دسته‌بندی انتخاب‌شده در سامانه یافت نشد.");
                }

                if (normalizedDoi is not null && db.Articles.Any(a =>
                        a.Id != articleId
                        && a.OwnerUserId == userId
                        && string.Equals(a.Doi, normalizedDoi, StringComparison.OrdinalIgnoreCase)))
                {
                    throw AppException.Conflict("این شناسه DOI برای مقاله دیگری در کتابخانه شما ثبت شده است.");
                }

                article.Title = request.Title.Trim();
                article.Authors = request.Authors.Trim();
                article.PublishYear = request.PublishYear;
                article.CategoryId = request.CategoryId;
                article.Doi = normalizedDoi;

                if (newSavedPath is not null)
                {
                    fileToDeleteAfterSave = oldRelativePath;
                    article.FilePathOrUrl = newSavedPath;
                    article.FileName = newSafeName;
                    article.FileSizeBytes = newFileSize;
                }
                else if (!string.IsNullOrWhiteSpace(request.ExternalUrl))
                {
                    if (existingHasStoredFile)
                    {
                        fileToDeleteAfterSave = oldRelativePath;
                    }
                    article.FilePathOrUrl = request.ExternalUrl.Trim();
                    article.FileName = null;
                    article.FileSizeBytes = 0;
                }

                return (true, article);
            });

            if (fileToDeleteAfterSave is not null)
            {
                DeleteStoredFileIfExists(fileToDeleteAfterSave);
            }

            return updated;
        }
        catch
        {
            DeleteStoredFileIfExists(newSavedPath);
            throw;
        }
    }

    public Article UpdateOwnerReadingStatus(int articleId, ReadingStatus newStatus, CurrentUserContext currentUser)
    {
        var userId = AccessGuard.EnsureAuthenticated(currentUser);
        InputValidator.ValidateReadingStatus(newStatus);

        return _store.ExecuteWrite(db =>
        {
            var article = db.Articles.FirstOrDefault(a => a.Id == articleId)
                ?? throw AppException.NotFound("مقاله مورد نظر یافت نشد.");

            if (article.OwnerUserId != userId)
            {
                throw AppException.Forbidden("فقط صاحب مقاله می‌تواند وضعیت مطالعه شخصی خود را تغییر دهد.");
            }

            if (!AllowedStatusTransitions.TryGetValue(article.OwnerReadingStatus, out var allowed)
                || !allowed.Contains(newStatus))
            {
                throw AppException.BadRequest("انتقال به این وضعیت مطالعه مجاز نیست.");
            }

            article.OwnerReadingStatus = newStatus;
            return (true, article);
        });
    }

    public async Task<Summary> SaveSummaryAsync(int articleId, SaveSummaryRequest request, CurrentUserContext currentUser)
    {
        var userId = AccessGuard.EnsureAuthenticated(currentUser);

        var oldAttachmentPath = _store.Read(db =>
        {
            var article = db.Articles.FirstOrDefault(a => a.Id == articleId)
                ?? throw AppException.NotFound("مقاله مورد نظر یافت نشد.");

            if (article.OwnerUserId != userId)
            {
                throw AppException.Forbidden("فقط صاحب مقاله مجاز به ثبت یا ویرایش خلاصه علمی و فایل ضمیمه است.");
            }

            return db.Summaries.FirstOrDefault(s => s.ArticleId == articleId)?.AttachmentFilePath;
        });

        InputValidator.ValidateSummary(request);

        string? newSavedPath = null;
        string? newSafeName = null;
        long newFileSize = 0;

        if (request.Attachment is not null)
        {
            (newSavedPath, newSafeName, newFileSize) = await SaveUploadedFileAsync(request.Attachment, "attachments");
        }

        string? fileToDeleteAfterSave = null;

        try
        {
            var saved = _store.ExecuteWrite(db =>
            {
                var article = db.Articles.FirstOrDefault(a => a.Id == articleId)
                    ?? throw AppException.NotFound("مقاله مورد نظر یافت نشد.");

                if (article.OwnerUserId != userId)
                {
                    throw AppException.Forbidden("فقط صاحب مقاله مجاز به ثبت یا ویرایش خلاصه علمی و فایل ضمیمه است.");
                }

                var summary = db.Summaries.FirstOrDefault(s => s.ArticleId == articleId);
                if (summary is null)
                {
                    summary = new Summary
                    {
                        Id = JsonDataStore.NextId(db.Summaries.Select(s => s.Id)),
                        ArticleId = articleId
                    };
                    db.Summaries.Add(summary);
                }

                summary.Content = request.Content.Trim();
                summary.UpdatedAt = DateTime.UtcNow;

                if (newSavedPath is not null)
                {
                    fileToDeleteAfterSave = oldAttachmentPath;
                    summary.AttachmentFileName = newSafeName;
                    summary.AttachmentFilePath = newSavedPath;
                    summary.AttachmentFileType = Path.GetExtension(newSafeName ?? string.Empty).TrimStart('.').ToLowerInvariant();
                    summary.AttachmentSizeBytes = newFileSize;
                }
                else if (request.RemoveAttachment)
                {
                    fileToDeleteAfterSave = oldAttachmentPath;
                    summary.AttachmentFileName = null;
                    summary.AttachmentFilePath = null;
                    summary.AttachmentFileType = null;
                    summary.AttachmentSizeBytes = 0;
                }

                return (true, summary);
            });

            if (fileToDeleteAfterSave is not null)
            {
                DeleteStoredFileIfExists(fileToDeleteAfterSave);
            }

            return saved;
        }
        catch
        {
            DeleteStoredFileIfExists(newSavedPath);
            throw;
        }
    }

    public void DeleteArticle(int articleId, CurrentUserContext currentUser)
    {
        var userId = AccessGuard.EnsureAuthenticated(currentUser);

        var filesToDelete = _store.ExecuteWrite(db =>
        {
            var article = db.Articles.FirstOrDefault(a => a.Id == articleId)
                ?? throw AppException.NotFound("مقاله مورد نظر یافت نشد.");

            if (article.OwnerUserId != userId && !currentUser.IsAdmin)
            {
                throw AppException.Forbidden("شما مجوز حذف این مقاله را ندارید.");
            }

            var paths = new List<string?> { article.FilePathOrUrl };
            paths.AddRange(db.Summaries.Where(s => s.ArticleId == articleId).Select(s => s.AttachmentFilePath));

            db.Summaries.RemoveAll(s => s.ArticleId == articleId);
            db.ArticleShares.RemoveAll(s => s.ArticleId == articleId);
            db.PersonalNotes.RemoveAll(n => n.ArticleId == articleId);
            db.Comments.RemoveAll(c => c.ArticleId == articleId);
            db.Articles.Remove(article);

            return (true, paths);
        });

        foreach (var path in filesToDelete)
        {
            DeleteStoredFileIfExists(path);
        }
    }

    public StoredFileDownload GetArticleFileForDownload(int articleId, CurrentUserContext currentUser)
    {
        var userId = AccessGuard.EnsureAuthenticated(currentUser);

        var (relativePath, downloadName) = _store.Read(db =>
        {
            var article = db.Articles.FirstOrDefault(a => a.Id == articleId)
                ?? throw AppException.NotFound("مقاله مورد نظر یافت نشد.");

            EnsureCanViewArticle(db, article, userId, currentUser.IsAdmin);

            if (IsExternalUrl(article.FilePathOrUrl))
            {
                throw AppException.BadRequest("این مقاله به‌صورت لینک اینترنتی ثبت شده و فایل قابل دانلود ندارد.");
            }

            return (article.FilePathOrUrl, article.FileName ?? Path.GetFileName(article.FilePathOrUrl));
        });

        return ResolveDownload(relativePath, downloadName);
    }

    public StoredFileDownload GetSummaryAttachmentForDownload(int articleId, CurrentUserContext currentUser)
    {
        var userId = AccessGuard.EnsureAuthenticated(currentUser);

        var (relativePath, downloadName) = _store.Read(db =>
        {
            var article = db.Articles.FirstOrDefault(a => a.Id == articleId)
                ?? throw AppException.NotFound("مقاله مورد نظر یافت نشد.");

            EnsureCanViewArticle(db, article, userId, currentUser.IsAdmin);

            var summary = db.Summaries.FirstOrDefault(s => s.ArticleId == articleId);
            if (summary is null || string.IsNullOrWhiteSpace(summary.AttachmentFilePath))
            {
                throw AppException.NotFound("فایل ضمیمه‌ای برای خلاصه این مقاله ثبت نشده است.");
            }

            return (summary.AttachmentFilePath, summary.AttachmentFileName ?? Path.GetFileName(summary.AttachmentFilePath));
        });

        return ResolveDownload(relativePath, downloadName);
    }

    public IReadOnlyList<CategorySummaryDto> GetCategoriesForSelection()
        => _store.Read(db => db.Categories
            .OrderBy(c => c.Title)
            .Select(c => new CategorySummaryDto
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                ArticleCount = db.Articles.Count(a => a.CategoryId == c.Id)
            })
            .ToList());

    private static void EnsureCanViewArticle(DatabaseSnapshot db, Article article, int userId, bool isAdmin)
    {
        var isOwner = article.OwnerUserId == userId;
        var isRecipient = db.ArticleShares.Any(s => s.ArticleId == article.Id && s.RecipientId == userId);

        if (!isOwner && !isRecipient && !isAdmin)
        {
            throw AppException.Forbidden("شما مجوز دسترسی به فایل‌های این مقاله را ندارید.");
        }
    }

    private static ArticleListItemDto MapArticleItem(
        DatabaseSnapshot db,
        Article article,
        ReadingStatus status,
        DateTime? sharedAt)
    {
        var owner = db.Users.FirstOrDefault(u => u.Id == article.OwnerUserId);
        var category = db.Categories.FirstOrDefault(c => c.Id == article.CategoryId);

        return new ArticleListItemDto
        {
            Id = article.Id,
            OwnerUserId = article.OwnerUserId,
            OwnerName = owner?.FullName ?? "نامشخص",
            CategoryId = article.CategoryId,
            CategoryTitle = category?.Title ?? "نامشخص",
            Title = article.Title,
            Authors = article.Authors,
            PublishYear = article.PublishYear,
            Doi = article.Doi,
            FilePathOrUrl = article.FilePathOrUrl,
            FileName = article.FileName,
            FileSizeBytes = article.FileSizeBytes,
            IsExternalLink = IsExternalUrl(article.FilePathOrUrl),
            ReadingStatus = status,
            HasSummary = db.Summaries.Any(s => s.ArticleId == article.Id && !string.IsNullOrWhiteSpace(s.Content)),
            SharesCount = db.ArticleShares.Count(s => s.ArticleId == article.Id),
            CommentsCount = db.Comments.Count(c => c.ArticleId == article.Id),
            CreatedAt = article.CreatedAt,
            SharedAt = sharedAt
        };
    }

    private static IEnumerable<ArticleListItemDto> ApplyFilters(
        DatabaseSnapshot db,
        IEnumerable<ArticleListItemDto> items,
        ArticleFilterQuery query)
    {
        if (query.CategoryId.HasValue && query.CategoryId.Value > 0)
        {
            items = items.Where(i => i.CategoryId == query.CategoryId.Value);
        }

        if (query.Status.HasValue)
        {
            items = items.Where(i => i.ReadingStatus == query.Status.Value);
        }

        var search = (query.Search ?? string.Empty).Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var summaryMap = db.Summaries
                .GroupBy(s => s.ArticleId)
                .ToDictionary(g => g.Key, g => g.First().Content);

            items = items.Where(i =>
                i.Title.Contains(search, StringComparison.OrdinalIgnoreCase)
                || i.Authors.Contains(search, StringComparison.OrdinalIgnoreCase)
                || (i.Doi?.Contains(search, StringComparison.OrdinalIgnoreCase) == true)
                || (summaryMap.TryGetValue(i.Id, out var summaryContent)
                    && summaryContent.Contains(search, StringComparison.OrdinalIgnoreCase)));
        }

        return items;
    }

    private async Task<(string RelativePath, string SafeOriginalName, long FileSize)> SaveUploadedFileAsync(
        FileUploadPayload file,
        string subFolder)
    {
        var safeOriginalName = Path.GetFileName(file.OriginalFileName);
        var ext = Path.GetExtension(safeOriginalName).ToLowerInvariant();
        var targetDir = Path.Combine(_uploadsRoot, subFolder);
        Directory.CreateDirectory(targetDir);

        var storedFileName = $"{Guid.NewGuid():N}{ext}";
        var physicalPath = Path.Combine(targetDir, storedFileName);

        await using var output = new FileStream(physicalPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.Content.CopyToAsync(output);

        var relativePath = $"uploads/{subFolder}/{storedFileName}";
        return (relativePath, safeOriginalName, file.SizeBytes);
    }

    private StoredFileDownload ResolveDownload(string relativePath, string downloadFileName)
    {
        var normalizedRel = relativePath.Replace('/', Path.DirectorySeparatorChar);
        var fullUploadsRoot = Path.GetFullPath(_uploadsRoot) + Path.DirectorySeparatorChar;
        var fullTargetPath = Path.GetFullPath(Path.Combine(_appDataDir, normalizedRel));

        if (!fullTargetPath.StartsWith(fullUploadsRoot, StringComparison.OrdinalIgnoreCase)
            || !File.Exists(fullTargetPath))
        {
            throw AppException.NotFound("فایل مورد نظر در دسترس نیست. لطفاً فایل را مجدداً بارگذاری کنید.");
        }

        var ext = Path.GetExtension(fullTargetPath).ToLowerInvariant();
        var contentType = ext switch
        {
            ".pdf" => "application/pdf",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            _ => "application/octet-stream"
        };

        return new StoredFileDownload(fullTargetPath, downloadFileName, contentType);
    }

    private void DeleteStoredFileIfExists(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || IsExternalUrl(relativePath))
        {
            return;
        }

        var normalizedRel = relativePath.Replace('/', Path.DirectorySeparatorChar);
        var fullUploadsRoot = Path.GetFullPath(_uploadsRoot) + Path.DirectorySeparatorChar;
        var fullTargetPath = Path.GetFullPath(Path.Combine(_appDataDir, normalizedRel));

        if (fullTargetPath.StartsWith(fullUploadsRoot, StringComparison.OrdinalIgnoreCase)
            && File.Exists(fullTargetPath))
        {
            File.Delete(fullTargetPath);
        }
    }

    private static bool IsExternalUrl(string? pathOrUrl)
        => !string.IsNullOrWhiteSpace(pathOrUrl)
           && (pathOrUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
               || pathOrUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase));
}