namespace Pazhoheshyar.Web.Models;

public class User
{
  public int Id { get; set; }
  public string FullName { get; set; } = string.Empty;
  public string Email { get; set; } = string.Empty;
  public string Password { get; set; } = string.Empty;
  public UserRole Role { get; set; } = UserRole.Researcher;
  public bool IsActive { get; set; } = true;
  public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Category
{
  public int Id { get; set; }
  public string Title { get; set; } = string.Empty;
  public string? Description { get; set; }
}

public class Article
{
  public int Id { get; set; }
  public int OwnerUserId { get; set; }
  public int CategoryId { get; set; }
  public string Title { get; set; } = string.Empty;
  public string Authors { get; set; } = string.Empty;
  public int PublishYear { get; set; }
  public string? Doi { get; set; }
  public string FilePathOrUrl { get; set; } = string.Empty;
  public string? FileName { get; set; }
  public long FileSizeBytes { get; set; }
  public ReadingStatus OwnerReadingStatus { get; set; } = ReadingStatus.ToRead;
  public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Summary
{
  public int Id { get; set; }
  public int ArticleId { get; set; }
  public string Content { get; set; } = string.Empty;
  public string? AttachmentFileName { get; set; }
  public string? AttachmentFilePath { get; set; }
  public string? AttachmentFileType { get; set; }
  public long AttachmentSizeBytes { get; set; }
  public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class ArticleShare
{
  public int Id { get; set; }
  public int ArticleId { get; set; }
  public int RecipientId { get; set; }
  public ReadingStatus RecipientReadingStatus { get; set; } = ReadingStatus.ToRead;
  public DateTime SharedAt { get; set; } = DateTime.UtcNow;
}

public class PersonalNote
{
  public int Id { get; set; }
  public int ArticleId { get; set; }
  public int UserId { get; set; }
  public string PrivateText { get; set; } = string.Empty;
  public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
  public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class Comment
{
  public int Id { get; set; }
  public int ArticleId { get; set; }
  public int UserId { get; set; }
  public string CommentText { get; set; } = string.Empty;
  public string? TargetSection { get; set; }
  public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}