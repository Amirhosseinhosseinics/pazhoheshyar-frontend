using Pazhoheshyar.Web.Models;

namespace Pazhoheshyar.Web.ViewModels;

// ----- فایل آپلودی مستقل از HTTP -----
public sealed record FileUploadPayload(string OriginalFileName, long SizeBytes, Stream Content);

// ----- احراز هویت و نشست موقت (فاز ۳) -----
public sealed class RegisterRequest
{
  public string FullName { get; set; } = string.Empty;
  public string Email { get; set; } = string.Empty;
  public string Password { get; set; } = string.Empty;
}

public sealed class LoginRequest
{
  public string Email { get; set; } = string.Empty;
  public string Password { get; set; } = string.Empty;
}

public sealed class UserSummaryDto
{
  public int Id { get; set; }
  public string FullName { get; set; } = string.Empty;
  public string Email { get; set; } = string.Empty;
  public UserRole Role { get; set; }
  public bool IsActive { get; set; }
  public DateTime CreatedAt { get; set; }
  public int OwnedArticlesCount { get; set; }
  public int SharedReceivedCount { get; set; }
}

// ----- مقالات و خلاصه علمی -----
public sealed class CreateArticleRequest
{
  public string Title { get; set; } = string.Empty;
  public string Authors { get; set; } = string.Empty;
  public int PublishYear { get; set; }
  public int CategoryId { get; set; }
  public string? Doi { get; set; }
  public string? ExternalUrl { get; set; }
  public FileUploadPayload? File { get; set; }
}

public sealed class UpdateArticleRequest
{
  public string Title { get; set; } = string.Empty;
  public string Authors { get; set; } = string.Empty;
  public int PublishYear { get; set; }
  public int CategoryId { get; set; }
  public string? Doi { get; set; }
  public string? ExternalUrl { get; set; }
  public FileUploadPayload? File { get; set; }
}

public sealed class SaveSummaryRequest
{
  public string Content { get; set; } = string.Empty;
  public FileUploadPayload? Attachment { get; set; }
  public bool RemoveAttachment { get; set; }
}

public sealed class ArticleFilterQuery
{
  public string? Search { get; set; }
  public int? CategoryId { get; set; }
  public ReadingStatus? Status { get; set; }
  public int Page { get; set; } = 1;
  public int PageSize { get; set; } = 10;
}

public sealed class PagedResult<T>
{
  public IReadOnlyList<T> Items { get; set; } = [];
  public int Page { get; set; }
  public int PageSize { get; set; }
  public int TotalCount { get; set; }
  public int TotalPages => TotalCount == 0 ? 1 : (int)Math.Ceiling((double)TotalCount / PageSize);
}

public sealed class ArticleListItemDto
{
  public int Id { get; set; }
  public int OwnerUserId { get; set; }
  public string OwnerName { get; set; } = string.Empty;
  public int CategoryId { get; set; }
  public string CategoryTitle { get; set; } = string.Empty;
  public string Title { get; set; } = string.Empty;
  public string Authors { get; set; } = string.Empty;
  public int PublishYear { get; set; }
  public string? Doi { get; set; }
  public string FilePathOrUrl { get; set; } = string.Empty;
  public string? FileName { get; set; }
  public long FileSizeBytes { get; set; }
  public bool IsExternalLink { get; set; }
  public ReadingStatus ReadingStatus { get; set; }
  public bool HasSummary { get; set; }
  public int SharesCount { get; set; }
  public int CommentsCount { get; set; }
  public DateTime CreatedAt { get; set; }
  public DateTime? SharedAt { get; set; }
}

public sealed class DashboardStatsDto
{
  public int TotalArticles { get; set; }
  public int ToReadCount { get; set; }
  public int ReadingCount { get; set; }
  public int CompletedCount { get; set; }
  public int SharedWithMeCount { get; set; }
}

public sealed class ArticleShareItemDto
{
  public int Id { get; set; }
  public int ArticleId { get; set; }
  public int RecipientId { get; set; }
  public string RecipientName { get; set; } = string.Empty;
  public string RecipientEmail { get; set; } = string.Empty;
  public ReadingStatus RecipientReadingStatus { get; set; }
  public DateTime SharedAt { get; set; }
}

public sealed class CommentItemDto
{
  public int Id { get; set; }
  public int ArticleId { get; set; }
  public int UserId { get; set; }
  public string AuthorName { get; set; } = string.Empty;
  public UserRole AuthorRole { get; set; }
  public string CommentText { get; set; } = string.Empty;
  public string? TargetSection { get; set; }
  public DateTime CreatedAt { get; set; }
  public bool CanEdit { get; set; }
  public bool CanDelete { get; set; }
}

public sealed class ArticleDetailsDto
{
  public required Article Article { get; set; }
  public string OwnerName { get; set; } = string.Empty;
  public string CategoryTitle { get; set; } = string.Empty;
  public Summary? Summary { get; set; }
  public ReadingStatus CurrentUserReadingStatus { get; set; }
  public bool IsOwner { get; set; }
  public bool IsRecipient { get; set; }
  public bool IsAdminViewer { get; set; }
  public bool CanEditArticle { get; set; }
  public bool CanDeleteArticle { get; set; }
  public bool CanEditSummary { get; set; }
  public bool CanManageShares { get; set; }
  public bool CanViewPrivateNotes { get; set; }
  public bool CanAddComment { get; set; }
  public bool IsExternalLink { get; set; }
  public IReadOnlyList<ArticleShareItemDto> Shares { get; set; } = [];
  public IReadOnlyList<PersonalNote> MyPrivateNotes { get; set; } = [];
  public IReadOnlyList<CommentItemDto> Comments { get; set; } = [];
}

// ----- اشتراک‌گذاری، یادداشت شخصی و نظر -----
public sealed class ShareArticleRequest
{
  public string RecipientEmail { get; set; } = string.Empty;
}

public sealed class NoteRequest
{
  public string PrivateText { get; set; } = string.Empty;
}

public sealed class CommentRequest
{
  public string CommentText { get; set; } = string.Empty;
  public string? TargetSection { get; set; }
}

// ----- دسته‌بندی و پنل مدیریت -----
public sealed class CategoryRequest
{
  public string Title { get; set; } = string.Empty;
  public string? Description { get; set; }
}

public sealed class CategorySummaryDto
{
  public int Id { get; set; }
  public string Title { get; set; } = string.Empty;
  public string? Description { get; set; }
  public int ArticleCount { get; set; }
}

public sealed class AdminKpiDto
{
  public int TotalResearchers { get; set; }
  public int TotalArticles { get; set; }
  public int TotalShares { get; set; }
  public int TotalComments { get; set; }
}

public sealed class CategoryDistributionDto
{
  public int CategoryId { get; set; }
  public string CategoryTitle { get; set; } = string.Empty;
  public int ArticleCount { get; set; }
  public int ShareCount { get; set; }
  public double Percentage { get; set; }
}

public sealed class ResearcherRankingDto
{
  public int UserId { get; set; }
  public string FullName { get; set; } = string.Empty;
  public string Email { get; set; } = string.Empty;
  public bool IsActive { get; set; }
  public int OwnedArticles { get; set; }
  public int CompletedArticles { get; set; }
  public int SharesGiven { get; set; }
  public int CommentsCount { get; set; }
}

public sealed class MonthlyProgressDto
{
  public string MonthKey { get; set; } = string.Empty;
  public int OwnerToRead { get; set; }
  public int OwnerReading { get; set; }
  public int OwnerCompleted { get; set; }
  public int SharedToRead { get; set; }
  public int SharedReading { get; set; }
  public int SharedCompleted { get; set; }
}

public sealed class ArticleDiscussionDto
{
  public int ArticleId { get; set; }
  public string Title { get; set; } = string.Empty;
  public string OwnerName { get; set; } = string.Empty;
  public int TotalComments { get; set; }
  public int GeneralComments { get; set; }
  public int SectionComments { get; set; }
}

public sealed class StorageReportDto
{
  public long ArticleFilesBytes { get; set; }
  public long AttachmentFilesBytes { get; set; }
  public long TotalBytes => ArticleFilesBytes + AttachmentFilesBytes;
  public double TotalMegabytes => Math.Round(TotalBytes / (1024d * 1024d), 2);
  public int PdfFilesCount { get; set; }
  public int DocxFilesCount { get; set; }
  public int ExternalLinksCount { get; set; }
}

public sealed class AdminReportsDto
{
  public required AdminKpiDto Kpi { get; set; }
  public IReadOnlyList<CategoryDistributionDto> CategoryDistribution { get; set; } = [];
  public IReadOnlyList<ResearcherRankingDto> ResearcherRanking { get; set; } = [];
  public IReadOnlyList<MonthlyProgressDto> MonthlyProgress { get; set; } = [];
  public IReadOnlyList<ArticleDiscussionDto> ArticleDiscussions { get; set; } = [];
  public required StorageReportDto Storage { get; set; }
}

public sealed record StoredFileDownload(string PhysicalPath, string DownloadFileName, string ContentType);