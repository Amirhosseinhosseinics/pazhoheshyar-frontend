using System.Globalization;
using Pazhoheshyar.Web.Data;
using Pazhoheshyar.Web.Middlewares;
using Pazhoheshyar.Web.Models;
using Pazhoheshyar.Web.Validators;
using Pazhoheshyar.Web.ViewModels;

namespace Pazhoheshyar.Web.Services;

public interface IAdminService
{
    AdminReportsDto GetReports(CurrentUserContext currentUser);
    IReadOnlyList<UserSummaryDto> GetAllUsers(CurrentUserContext currentUser);
    UserSummaryDto SetUserActiveStatus(int targetUserId, bool isActive, CurrentUserContext currentUser);
    IReadOnlyList<CategorySummaryDto> GetAllCategories(CurrentUserContext currentUser);
    Category CreateCategory(CategoryRequest request, CurrentUserContext currentUser);
    Category UpdateCategory(int categoryId, CategoryRequest request, CurrentUserContext currentUser);
    void DeleteCategory(int categoryId, CurrentUserContext currentUser);
    IReadOnlyList<ArticleListItemDto> GetAllArticlesForModeration(CurrentUserContext currentUser);
    void ResetDataToSeed(CurrentUserContext currentUser);
}

public class AdminService : IAdminService
{
    private readonly IJsonDataStore _store;

    public AdminService(IJsonDataStore store)
    {
        _store = store;
    }

    public AdminReportsDto GetReports(CurrentUserContext currentUser)
    {
        AccessGuard.EnsureAdmin(currentUser);

        return _store.Read(db =>
        {
            var userMap = db.Users.ToDictionary(u => u.Id);
            var totalArticles = db.Articles.Count;

            var kpi = new AdminKpiDto
            {
                TotalResearchers = db.Users.Count(u => u.Role == UserRole.Researcher),
                TotalArticles = totalArticles,
                TotalShares = db.ArticleShares.Count,
                TotalComments = db.Comments.Count
            };

            var categoryDistribution = db.Categories
                .Select(c =>
                {
                    var catArticleIds = db.Articles.Where(a => a.CategoryId == c.Id).Select(a => a.Id).ToHashSet();
                    var count = catArticleIds.Count;
                    return new CategoryDistributionDto
                    {
                        CategoryId = c.Id,
                        CategoryTitle = c.Title,
                        ArticleCount = count,
                        ShareCount = db.ArticleShares.Count(s => catArticleIds.Contains(s.ArticleId)),
                        Percentage = totalArticles == 0 ? 0 : Math.Round(count * 100d / totalArticles, 1)
                    };
                })
                .OrderByDescending(c => c.ArticleCount)
                .ThenBy(c => c.CategoryTitle)
                .ToList();

            var researcherRanking = db.Users
                .Where(u => u.Role == UserRole.Researcher)
                .Select(u =>
                {
                    var ownedIds = db.Articles.Where(a => a.OwnerUserId == u.Id).Select(a => a.Id).ToHashSet();
                    return new ResearcherRankingDto
                    {
                        UserId = u.Id,
                        FullName = u.FullName,
                        Email = u.Email,
                        IsActive = u.IsActive,
                        OwnedArticles = ownedIds.Count,
                        CompletedArticles = db.Articles.Count(a => a.OwnerUserId == u.Id && a.OwnerReadingStatus == ReadingStatus.Completed),
                        SharesGiven = db.ArticleShares.Count(s => ownedIds.Contains(s.ArticleId)),
                        CommentsCount = db.Comments.Count(c => c.UserId == u.Id)
                    };
                })
                .OrderByDescending(r => r.OwnedArticles)
                .ThenByDescending(r => r.CompletedArticles)
                .ThenByDescending(r => r.CommentsCount)
                .ToList();

            var ownerMonths = db.Articles.Select(a => a.CreatedAt.ToString("yyyy-MM", CultureInfo.InvariantCulture));
            var shareMonths = db.ArticleShares.Select(s => s.SharedAt.ToString("yyyy-MM", CultureInfo.InvariantCulture));
            var allMonths = ownerMonths.Concat(shareMonths).Distinct().OrderByDescending(m => m).ToList();

            var monthlyProgress = allMonths.Select(m => new MonthlyProgressDto
            {
                MonthKey = m,
                OwnerToRead = db.Articles.Count(a => a.CreatedAt.ToString("yyyy-MM", CultureInfo.InvariantCulture) == m && a.OwnerReadingStatus == ReadingStatus.ToRead),
                OwnerReading = db.Articles.Count(a => a.CreatedAt.ToString("yyyy-MM", CultureInfo.InvariantCulture) == m && a.OwnerReadingStatus == ReadingStatus.Reading),
                OwnerCompleted = db.Articles.Count(a => a.CreatedAt.ToString("yyyy-MM", CultureInfo.InvariantCulture) == m && a.OwnerReadingStatus == ReadingStatus.Completed),
                SharedToRead = db.ArticleShares.Count(s => s.SharedAt.ToString("yyyy-MM", CultureInfo.InvariantCulture) == m && s.RecipientReadingStatus == ReadingStatus.ToRead),
                SharedReading = db.ArticleShares.Count(s => s.SharedAt.ToString("yyyy-MM", CultureInfo.InvariantCulture) == m && s.RecipientReadingStatus == ReadingStatus.Reading),
                SharedCompleted = db.ArticleShares.Count(s => s.SharedAt.ToString("yyyy-MM", CultureInfo.InvariantCulture) == m && s.RecipientReadingStatus == ReadingStatus.Completed)
            }).ToList();

            var articleDiscussions = db.Articles
                .Select(a =>
                {
                    var artComments = db.Comments.Where(c => c.ArticleId == a.Id).ToList();
                    var sectionCount = artComments.Count(c => !string.IsNullOrWhiteSpace(c.TargetSection));
                    userMap.TryGetValue(a.OwnerUserId, out var owner);
                    return new ArticleDiscussionDto
                    {
                        ArticleId = a.Id,
                        Title = a.Title,
                        OwnerName = owner?.FullName ?? "نامشخص",
                        TotalComments = artComments.Count,
                        GeneralComments = artComments.Count - sectionCount,
                        SectionComments = sectionCount
                    };
                })
                .OrderByDescending(d => d.TotalComments)
                .ThenBy(d => d.Title)
                .ToList();

            var articleFileNames = db.Articles.Where(a => !string.IsNullOrWhiteSpace(a.FileName)).Select(a => a.FileName!);
            var attachmentNames = db.Summaries.Where(s => !string.IsNullOrWhiteSpace(s.AttachmentFileName)).Select(s => s.AttachmentFileName!);
            var allNames = articleFileNames.Concat(attachmentNames).ToList();

            var storage = new StorageReportDto
            {
                ArticleFilesBytes = db.Articles.Sum(a => a.FileSizeBytes),
                AttachmentFilesBytes = db.Summaries.Sum(s => s.AttachmentSizeBytes),
                PdfFilesCount = allNames.Count(n => n.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)),
                DocxFilesCount = allNames.Count(n => n.EndsWith(".docx", StringComparison.OrdinalIgnoreCase)),
                ExternalLinksCount = db.Articles.Count(a => string.IsNullOrWhiteSpace(a.FileName))
            };

            return new AdminReportsDto
            {
                Kpi = kpi,
                CategoryDistribution = categoryDistribution,
                ResearcherRanking = researcherRanking,
                MonthlyProgress = monthlyProgress,
                ArticleDiscussions = articleDiscussions,
                Storage = storage
            };
        });
    }

    public IReadOnlyList<UserSummaryDto> GetAllUsers(CurrentUserContext currentUser)
    {
        AccessGuard.EnsureAdmin(currentUser);

        return _store.Read(db => db.Users
            .OrderBy(u => u.Role == UserRole.Admin ? 0 : 1)
            .ThenBy(u => u.Id)
            .Select(u => new UserSummaryDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                Role = u.Role,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                OwnedArticlesCount = db.Articles.Count(a => a.OwnerUserId == u.Id),
                SharedReceivedCount = db.ArticleShares.Count(s => s.RecipientId == u.Id)
            })
            .ToList());
    }

    public UserSummaryDto SetUserActiveStatus(int targetUserId, bool isActive, CurrentUserContext currentUser)
    {
        var adminId = AccessGuard.EnsureAdmin(currentUser);

        if (targetUserId == adminId && !isActive)
        {
            throw AppException.BadRequest("مدیر سیستم نمی‌تواند حساب کاربری خودش را مسدود کند.");
        }

        return _store.ExecuteWrite(db =>
        {
            var user = db.Users.FirstOrDefault(u => u.Id == targetUserId)
                ?? throw AppException.NotFound("کاربر مورد نظر یافت نشد.");

            user.IsActive = isActive;

            var dto = new UserSummaryDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                OwnedArticlesCount = db.Articles.Count(a => a.OwnerUserId == user.Id),
                SharedReceivedCount = db.ArticleShares.Count(s => s.RecipientId == user.Id)
            };

            return (true, dto);
        });
    }

    public IReadOnlyList<CategorySummaryDto> GetAllCategories(CurrentUserContext currentUser)
    {
        AccessGuard.EnsureAdmin(currentUser);

        return _store.Read(db => db.Categories
            .OrderBy(c => c.Id)
            .Select(c => new CategorySummaryDto
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                ArticleCount = db.Articles.Count(a => a.CategoryId == c.Id)
            })
            .ToList());
    }

    public Category CreateCategory(CategoryRequest request, CurrentUserContext currentUser)
    {
        AccessGuard.EnsureAdmin(currentUser);
        InputValidator.ValidateCategory(request);

        var title = request.Title.Trim();
        var description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();

        return _store.ExecuteWrite(db =>
        {
            var duplicate = db.Categories.Any(c =>
                string.Equals(c.Title, title, StringComparison.OrdinalIgnoreCase));

            if (duplicate)
            {
                throw AppException.Conflict("دسته‌بندی با این عنوان قبلاً ثبت شده است.");
            }

            var category = new Category
            {
                Id = JsonDataStore.NextId(db.Categories.Select(c => c.Id)),
                Title = title,
                Description = description
            };

            db.Categories.Add(category);
            return (true, category);
        });
    }

    public Category UpdateCategory(int categoryId, CategoryRequest request, CurrentUserContext currentUser)
    {
        AccessGuard.EnsureAdmin(currentUser);
        InputValidator.ValidateCategory(request);

        var title = request.Title.Trim();
        var description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();

        return _store.ExecuteWrite(db =>
        {
            var category = db.Categories.FirstOrDefault(c => c.Id == categoryId)
                ?? throw AppException.NotFound("دسته‌بندی مورد نظر یافت نشد.");

            var duplicate = db.Categories.Any(c =>
                c.Id != categoryId && string.Equals(c.Title, title, StringComparison.OrdinalIgnoreCase));

            if (duplicate)
            {
                throw AppException.Conflict("عنوان جدید با یک دسته‌بندی دیگر تداخل دارد.");
            }

            category.Title = title;
            category.Description = description;
            return (true, category);
        });
    }

    public void DeleteCategory(int categoryId, CurrentUserContext currentUser)
    {
        AccessGuard.EnsureAdmin(currentUser);

        _store.ExecuteWrite(db =>
        {
            var category = db.Categories.FirstOrDefault(c => c.Id == categoryId)
                ?? throw AppException.NotFound("دسته‌بندی مورد نظر یافت نشد.");

            var hasArticles = db.Articles.Any(a => a.CategoryId == categoryId);
            if (hasArticles)
            {
                throw AppException.Conflict("امکان حذف دسته‌بندی دارای مقاله فعال وجود ندارد.");
            }

            db.Categories.Remove(category);
            return (true, true);
        });
    }

    public IReadOnlyList<ArticleListItemDto> GetAllArticlesForModeration(CurrentUserContext currentUser)
    {
        AccessGuard.EnsureAdmin(currentUser);

        return _store.Read(db =>
        {
            var userMap = db.Users.ToDictionary(u => u.Id);
            var catMap = db.Categories.ToDictionary(c => c.Id);

            return db.Articles
                .OrderByDescending(a => a.CreatedAt)
                .ThenByDescending(a => a.Id)
                .Select(a =>
                {
                    userMap.TryGetValue(a.OwnerUserId, out var owner);
                    catMap.TryGetValue(a.CategoryId, out var cat);
                    return new ArticleListItemDto
                    {
                        Id = a.Id,
                        OwnerUserId = a.OwnerUserId,
                        OwnerName = owner?.FullName ?? "نامشخص",
                        CategoryId = a.CategoryId,
                        CategoryTitle = cat?.Title ?? "نامشخص",
                        Title = a.Title,
                        Authors = a.Authors,
                        PublishYear = a.PublishYear,
                        Doi = a.Doi,
                        FilePathOrUrl = a.FilePathOrUrl,
                        FileName = a.FileName,
                        FileSizeBytes = a.FileSizeBytes,
                        IsExternalLink = a.FilePathOrUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                                         || a.FilePathOrUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase),
                        ReadingStatus = a.OwnerReadingStatus,
                        HasSummary = db.Summaries.Any(s => s.ArticleId == a.Id && !string.IsNullOrWhiteSpace(s.Content)),
                        SharesCount = db.ArticleShares.Count(s => s.ArticleId == a.Id),
                        CommentsCount = db.Comments.Count(c => c.ArticleId == a.Id),
                        CreatedAt = a.CreatedAt
                    };
                })
                .ToList();
        });
    }

    public void ResetDataToSeed(CurrentUserContext currentUser)
    {
        AccessGuard.EnsureAdmin(currentUser);
        _store.ResetToSeed();
    }
}