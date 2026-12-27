using Pazhoheshyar.Web.Data;
using Pazhoheshyar.Web.Middlewares;
using Pazhoheshyar.Web.Models;
using Pazhoheshyar.Web.Validators;
using Pazhoheshyar.Web.ViewModels;

namespace Pazhoheshyar.Web.Services;

public interface ICollaborationService
{
  ArticleShare ShareArticle(int articleId, ShareArticleRequest request, CurrentUserContext currentUser);
  void RevokeShare(int articleId, int recipientId, CurrentUserContext currentUser);
  ArticleShare UpdateRecipientReadingStatus(int articleId, ReadingStatus newStatus, CurrentUserContext currentUser);

  IReadOnlyList<PersonalNote> GetMyNotes(int articleId, CurrentUserContext currentUser);
  PersonalNote AddNote(int articleId, NoteRequest request, CurrentUserContext currentUser);
  PersonalNote UpdateNote(int noteId, NoteRequest request, CurrentUserContext currentUser);
  void DeleteNote(int noteId, CurrentUserContext currentUser);

  Comment AddComment(int articleId, CommentRequest request, CurrentUserContext currentUser);
  Comment UpdateComment(int commentId, CommentRequest request, CurrentUserContext currentUser);
  void DeleteComment(int commentId, CurrentUserContext currentUser);
}

public class CollaborationService : ICollaborationService
{
  private readonly IJsonDataStore _store;

  public CollaborationService(IJsonDataStore store)
  {
    _store = store;
  }

  public ArticleShare ShareArticle(int articleId, ShareArticleRequest request, CurrentUserContext currentUser)
  {
    var userId = AccessGuard.EnsureAuthenticated(currentUser);
    InputValidator.ValidateShare(request);

    var targetEmail = InputValidator.NormalizeEmail(request.RecipientEmail);

    return _store.ExecuteWrite(db =>
    {
      var article = db.Articles.FirstOrDefault(a => a.Id == articleId)
              ?? throw AppException.NotFound("مقاله مورد نظر یافت نشد.");

      if (article.OwnerUserId != userId)
      {
        throw AppException.Forbidden("فقط صاحب مقاله مجاز به اشتراک‌گذاری آن با دیگران است.");
      }

      var recipient = db.Users.FirstOrDefault(u =>
              string.Equals(u.Email, targetEmail, StringComparison.OrdinalIgnoreCase))
              ?? throw AppException.NotFound("کاربری با این ایمیل در سامانه یافت نشد.");

      if (!recipient.IsActive)
      {
        throw AppException.BadRequest("حساب کاربری مقصد مسدود است و امکان اشتراک‌گذاری با او وجود ندارد.");
      }

      // قانون BR-08: ممنوعیت اشتراک‌گذاری با خود
      if (recipient.Id == userId)
      {
        throw AppException.BadRequest("امکان اشتراک‌گذاری مقاله با خودتان وجود ندارد (قانون BR-08).");
      }

      // قانون BR-08: ممنوعیت اشتراک تکراری
      var duplicate = db.ArticleShares.Any(s => s.ArticleId == articleId && s.RecipientId == recipient.Id);
      if (duplicate)
      {
        throw AppException.Conflict("این مقاله قبلاً با این کاربر به اشتراک گذاشته شده است (قانون BR-08).");
      }

      var share = new ArticleShare
      {
        Id = JsonDataStore.NextId(db.ArticleShares.Select(s => s.Id)),
        ArticleId = articleId,
        RecipientId = recipient.Id,
        RecipientReadingStatus = ReadingStatus.ToRead,
        SharedAt = DateTime.UtcNow
      };

      db.ArticleShares.Add(share);
      return (true, share);
    });
  }

  public void RevokeShare(int articleId, int recipientId, CurrentUserContext currentUser)
  {
    var userId = AccessGuard.EnsureAuthenticated(currentUser);

    _store.ExecuteWrite(db =>
    {
      var article = db.Articles.FirstOrDefault(a => a.Id == articleId)
              ?? throw AppException.NotFound("مقاله مورد نظر یافت نشد.");

      if (article.OwnerUserId != userId && !currentUser.IsAdmin)
      {
        throw AppException.Forbidden("فقط صاحب مقاله یا مدیر سیستم می‌تواند اشتراک را لغو کند.");
      }

      var share = db.ArticleShares.FirstOrDefault(s => s.ArticleId == articleId && s.RecipientId == recipientId)
              ?? throw AppException.NotFound("سابقه اشتراک برای این کاربر یافت نشد.");

      // قانون BR-05: با لغو اشتراک، دسترسی و یادداشت‌های شخصی گیرنده حذف می‌شوند اما نظراتش حفظ می‌گردند.
      db.ArticleShares.Remove(share);
      db.PersonalNotes.RemoveAll(n => n.ArticleId == articleId && n.UserId == recipientId);

      return (true, true);
    });
  }

  public ArticleShare UpdateRecipientReadingStatus(int articleId, ReadingStatus newStatus, CurrentUserContext currentUser)
  {
    var userId = AccessGuard.EnsureAuthenticated(currentUser);
    InputValidator.ValidateReadingStatus(newStatus);

    return _store.ExecuteWrite(db =>
    {
      var share = db.ArticleShares.FirstOrDefault(s => s.ArticleId == articleId && s.RecipientId == userId)
              ?? throw AppException.Forbidden("این مقاله با شما به اشتراک گذاشته نشده است.");

      // قانون BR-06: تغییر وضعیت مطالعه گیرنده کاملاً مستقل از وضعیت صاحب مقاله است.
      share.RecipientReadingStatus = newStatus;
      return (true, share);
    });
  }

  public IReadOnlyList<PersonalNote> GetMyNotes(int articleId, CurrentUserContext currentUser)
  {
    var userId = AccessGuard.EnsureAuthenticated(currentUser);

    return _store.Read(db =>
    {
      EnsurePrivateNoteAccess(db, articleId, userId);
      return db.PersonalNotes
              .Where(n => n.ArticleId == articleId && n.UserId == userId)
              .OrderByDescending(n => n.UpdatedAt)
              .ToList();
    });
  }

  public PersonalNote AddNote(int articleId, NoteRequest request, CurrentUserContext currentUser)
  {
    var userId = AccessGuard.EnsureAuthenticated(currentUser);
    InputValidator.ValidateNote(request);

    return _store.ExecuteWrite(db =>
    {
      EnsurePrivateNoteAccess(db, articleId, userId);

      var now = DateTime.UtcNow;
      var note = new PersonalNote
      {
        Id = JsonDataStore.NextId(db.PersonalNotes.Select(n => n.Id)),
        ArticleId = articleId,
        UserId = userId,
        PrivateText = request.PrivateText.Trim(),
        CreatedAt = now,
        UpdatedAt = now
      };

      db.PersonalNotes.Add(note);
      return (true, note);
    });
  }

  public PersonalNote UpdateNote(int noteId, NoteRequest request, CurrentUserContext currentUser)
  {
    var userId = AccessGuard.EnsureAuthenticated(currentUser);
    InputValidator.ValidateNote(request);

    return _store.ExecuteWrite(db =>
    {
      var note = db.PersonalNotes.FirstOrDefault(n => n.Id == noteId)
              ?? throw AppException.NotFound("یادداشت مورد نظر یافت نشد.");

      // قانون BR-02: تنها نویسنده یادداشت مجاز به ویرایش آن است.
      if (note.UserId != userId)
      {
        throw AppException.Forbidden("شما مجوز دسترسی یا ویرایش یادداشت شخصی کاربر دیگر را ندارید (قانون BR-02).");
      }

      note.PrivateText = request.PrivateText.Trim();
      note.UpdatedAt = DateTime.UtcNow;
      return (true, note);
    });
  }

  public void DeleteNote(int noteId, CurrentUserContext currentUser)
  {
    var userId = AccessGuard.EnsureAuthenticated(currentUser);

    _store.ExecuteWrite(db =>
    {
      var note = db.PersonalNotes.FirstOrDefault(n => n.Id == noteId)
              ?? throw AppException.NotFound("یادداشت مورد نظر یافت نشد.");

      if (note.UserId != userId)
      {
        throw AppException.Forbidden("شما مجوز حذف یادداشت شخصی کاربر دیگر را ندارید (قانون BR-02).");
      }

      db.PersonalNotes.Remove(note);
      return (true, true);
    });
  }

  public Comment AddComment(int articleId, CommentRequest request, CurrentUserContext currentUser)
  {
    var userId = AccessGuard.EnsureAuthenticated(currentUser);
    InputValidator.ValidateComment(request);

    return _store.ExecuteWrite(db =>
    {
      var article = db.Articles.FirstOrDefault(a => a.Id == articleId)
              ?? throw AppException.NotFound("مقاله مورد نظر یافت نشد.");

      var isOwner = article.OwnerUserId == userId;
      var isRecipient = db.ArticleShares.Any(s => s.ArticleId == articleId && s.RecipientId == userId);

      if (!isOwner && !isRecipient)
      {
        throw AppException.Forbidden("فقط صاحب مقاله یا کاربران دارای اشتراک فعال می‌توانند نظر ثبت کنند.");
      }

      var targetSection = string.IsNullOrWhiteSpace(request.TargetSection)
              ? null
              : request.TargetSection.Trim();

      var comment = new Comment
      {
        Id = JsonDataStore.NextId(db.Comments.Select(c => c.Id)),
        ArticleId = articleId,
        UserId = userId,
        CommentText = request.CommentText.Trim(),
        TargetSection = targetSection,
        CreatedAt = DateTime.UtcNow
      };

      db.Comments.Add(comment);
      return (true, comment);
    });
  }

  public Comment UpdateComment(int commentId, CommentRequest request, CurrentUserContext currentUser)
  {
    var userId = AccessGuard.EnsureAuthenticated(currentUser);
    InputValidator.ValidateComment(request);

    return _store.ExecuteWrite(db =>
    {
      var comment = db.Comments.FirstOrDefault(c => c.Id == commentId)
              ?? throw AppException.NotFound("نظر مورد نظر یافت نشد.");

      if (comment.UserId != userId)
      {
        throw AppException.Forbidden("فقط نویسنده نظر می‌تواند متن آن را ویرایش کند.");
      }

      comment.CommentText = request.CommentText.Trim();
      comment.TargetSection = string.IsNullOrWhiteSpace(request.TargetSection)
              ? null
              : request.TargetSection.Trim();

      return (true, comment);
    });
  }

  public void DeleteComment(int commentId, CurrentUserContext currentUser)
  {
    var userId = AccessGuard.EnsureAuthenticated(currentUser);

    _store.ExecuteWrite(db =>
    {
      var comment = db.Comments.FirstOrDefault(c => c.Id == commentId)
              ?? throw AppException.NotFound("نظر مورد نظر یافت نشد.");

      var article = db.Articles.FirstOrDefault(a => a.Id == comment.ArticleId);
      var isArticleOwner = article is not null && article.OwnerUserId == userId;

      if (comment.UserId != userId && !isArticleOwner && !currentUser.IsAdmin)
      {
        throw AppException.Forbidden("شما مجوز حذف این نظر را ندارید.");
      }

      db.Comments.Remove(comment);
      return (true, true);
    });
  }

  private static void EnsurePrivateNoteAccess(DatabaseSnapshot db, int articleId, int userId)
  {
    var article = db.Articles.FirstOrDefault(a => a.Id == articleId)
        ?? throw AppException.NotFound("مقاله مورد نظر یافت نشد.");

    var isOwner = article.OwnerUserId == userId;
    var isRecipient = db.ArticleShares.Any(s => s.ArticleId == articleId && s.RecipientId == userId);

    if (!isOwner && !isRecipient)
    {
      throw AppException.Forbidden("طبق قانون BR-02، یادداشت‌های شخصی محرمانه هستند و فقط برای صاحب مقاله یا گیرنده اشتراک (برای یادداشت خودشان) قابل دسترسی‌اند.");
    }
  }
}