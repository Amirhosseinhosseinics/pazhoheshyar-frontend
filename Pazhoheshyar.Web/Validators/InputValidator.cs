using System.Net.Mail;
using System.Text.RegularExpressions;
using Pazhoheshyar.Web.Models;
using Pazhoheshyar.Web.ViewModels;

namespace Pazhoheshyar.Web.Validators;

public static class InputValidator
{
  public const long MaxFileSizeBytes = 20L * 1024 * 1024; // 20 MB

  private static readonly string[] AllowedExtensions = [".pdf", ".docx"];

  private static readonly Regex EmailShapeRegex = new(
      @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
      RegexOptions.Compiled);

  private static readonly Regex DoiRegex = new(
      @"^10\.\d{4,9}/[-._;()/:A-Za-z0-9]+$",
      RegexOptions.Compiled);

  private static readonly Regex SpecialCharRegex = new(
      @"[^a-zA-Z0-9\s]",
      RegexOptions.Compiled);

  public static string NormalizeEmail(string? email)
      => (email ?? string.Empty).Trim().ToLowerInvariant();

  public static string? NormalizeDoi(string? doi)
  {
    var trimmed = (doi ?? string.Empty).Trim();
    return string.IsNullOrEmpty(trimmed) ? null : trimmed;
  }

  public static void ValidateRegister(RegisterRequest request)
  {
    var errors = new List<string>();
    var fullName = (request.FullName ?? string.Empty).Trim();
    var email = NormalizeEmail(request.Email);
    var password = request.Password ?? string.Empty;

    if (fullName.Length < 3 || fullName.Length > 100)
    {
      errors.Add("نام و نام خانوادگی باید بین ۳ تا ۱۰۰ کاراکتر باشد.");
    }

    if (!IsValidEmail(email))
    {
      errors.Add("فرمت ایمیل واردشده نامعتبر است.");
    }

    if (password.Length < 8 || password.Length > 100 || !SpecialCharRegex.IsMatch(password))
    {
      errors.Add("رمز عبور باید حداقل ۸ کاراکتر و شامل حداقل یک کاراکتر خاص (مثل @، #، !) باشد.");
    }

    ThrowIfAny(errors);
  }

  public static void ValidateLogin(LoginRequest request)
  {
    var errors = new List<string>();

    if (!IsValidEmail(NormalizeEmail(request.Email)))
    {
      errors.Add("ایمیل واردشده نامعتبر است.");
    }

    if (string.IsNullOrEmpty(request.Password))
    {
      errors.Add("رمز عبور الزامی است.");
    }

    ThrowIfAny(errors);
  }

  public static void ValidateArticleCreate(CreateArticleRequest request)
  {
    var errors = new List<string>();
    ValidateArticleCore(request.Title, request.Authors, request.PublishYear, request.CategoryId, request.Doi, errors);

    var hasFile = request.File is not null;
    var hasUrl = !string.IsNullOrWhiteSpace(request.ExternalUrl);

    if (!hasFile && !hasUrl)
    {
      errors.Add("انتخاب فایل مقاله (.pdf یا .docx) یا وارد کردن لینک معتبر اینترنتی الزامی است.");
    }
    else if (hasFile)
    {
      ValidateUploadedFile(request.File!, "فایل مقاله", errors);
    }
    else if (!IsValidHttpUrl(request.ExternalUrl))
    {
      errors.Add("آدرس اینترنتی مقاله باید با http:// یا https:// شروع شود و معتبر باشد.");
    }

    ThrowIfAny(errors);
  }

  public static void ValidateArticleUpdate(UpdateArticleRequest request, bool alreadyHasStoredFile)
  {
    var errors = new List<string>();
    ValidateArticleCore(request.Title, request.Authors, request.PublishYear, request.CategoryId, request.Doi, errors);

    var hasNewFile = request.File is not null;
    var hasUrl = !string.IsNullOrWhiteSpace(request.ExternalUrl);

    if (hasNewFile)
    {
      ValidateUploadedFile(request.File!, "فایل مقاله", errors);
    }
    else if (hasUrl)
    {
      if (!IsValidHttpUrl(request.ExternalUrl))
      {
        errors.Add("آدرس اینترنتی مقاله باید با http:// یا https:// شروع شود و معتبر باشد.");
      }
    }
    else if (!alreadyHasStoredFile)
    {
      errors.Add("باید فایل مقاله یا لینک معتبر اینترنتی برای مقاله مشخص باشد.");
    }

    ThrowIfAny(errors);
  }

  public static void ValidateSummary(SaveSummaryRequest request)
  {
    var errors = new List<string>();
    var content = (request.Content ?? string.Empty).Trim();

    if (content.Length < 5 || content.Length > 10000)
    {
      errors.Add("متن خلاصه علمی باید بین ۵ تا ۱۰۰۰۰ کاراکتر باشد.");
    }

    if (request.Attachment is not null)
    {
      ValidateUploadedFile(request.Attachment, "فایل ضمیمه خلاصه", errors);
    }

    ThrowIfAny(errors);
  }

  public static void ValidateShare(ShareArticleRequest request)
  {
    var errors = new List<string>();

    if (!IsValidEmail(NormalizeEmail(request.RecipientEmail)))
    {
      errors.Add("لطفاً ایمیل معتبر کاربر مقصد را وارد کنید.");
    }

    ThrowIfAny(errors);
  }

  public static void ValidateNote(NoteRequest request)
  {
    var errors = new List<string>();
    var text = (request.PrivateText ?? string.Empty).Trim();

    if (text.Length < 2 || text.Length > 5000)
    {
      errors.Add("متن یادداشت شخصی باید بین ۲ تا ۵۰۰۰ کاراکتر باشد.");
    }

    ThrowIfAny(errors);
  }

  public static void ValidateComment(CommentRequest request)
  {
    var errors = new List<string>();
    var text = (request.CommentText ?? string.Empty).Trim();
    var section = (request.TargetSection ?? string.Empty).Trim();

    if (text.Length < 2 || text.Length > 2000)
    {
      errors.Add("متن نظر باید بین ۲ تا ۲۰۰۰ کاراکتر باشد.");
    }

    if (section.Length > 150)
    {
      errors.Add("عنوان بخش یا صفحه هدف نباید بیشتر از ۱۵۰ کاراکتر باشد.");
    }

    ThrowIfAny(errors);
  }

  public static void ValidateCategory(CategoryRequest request)
  {
    var errors = new List<string>();
    var title = (request.Title ?? string.Empty).Trim();
    var description = (request.Description ?? string.Empty).Trim();

    if (title.Length < 2 || title.Length > 100)
    {
      errors.Add("عنوان دسته‌بندی باید بین ۲ تا ۱۰۰ کاراکتر باشد.");
    }

    if (description.Length > 500)
    {
      errors.Add("توضیحات دسته‌بندی نباید بیشتر از ۵۰۰ کاراکتر باشد.");
    }

    ThrowIfAny(errors);
  }

  public static void ValidateReadingStatus(ReadingStatus status)
  {
    if (!Enum.IsDefined(typeof(ReadingStatus), status))
    {
      throw AppException.BadRequest("وضعیت مطالعه انتخاب‌شده نامعتبر است.");
    }
  }

  public static bool IsAllowedExtension(string? fileName)
  {
    var ext = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
    return AllowedExtensions.Contains(ext);
  }

  public static bool IsValidHttpUrl(string? url)
  {
    var trimmed = (url ?? string.Empty).Trim();
    if (trimmed.Length > 1000)
    {
      return false;
    }

    return Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
           && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
  }

  private static void ValidateArticleCore(
      string? title,
      string? authors,
      int publishYear,
      int categoryId,
      string? doi,
      List<string> errors)
  {
    var cleanTitle = (title ?? string.Empty).Trim();
    var cleanAuthors = (authors ?? string.Empty).Trim();
    var cleanDoi = NormalizeDoi(doi);
    var maxYear = DateTime.UtcNow.Year + 1;

    if (cleanTitle.Length < 3 || cleanTitle.Length > 250)
    {
      errors.Add("عنوان مقاله باید بین ۳ تا ۲۵۰ کاراکتر باشد.");
    }

    if (cleanAuthors.Length < 2 || cleanAuthors.Length > 250)
    {
      errors.Add("نام نویسندگان باید بین ۲ تا ۲۵۰ کاراکتر باشد.");
    }

    if (publishYear < 1900 || publishYear > maxYear)
    {
      errors.Add($"سال انتشار باید عددی بین ۱۹۰۰ تا {maxYear} باشد.");
    }

    if (categoryId <= 0)
    {
      errors.Add("انتخاب دسته‌بندی معتبر الزامی است.");
    }

    if (cleanDoi is not null && (cleanDoi.Length > 150 || !DoiRegex.IsMatch(cleanDoi)))
    {
      errors.Add("فرمت شناسه DOI نامعتبر است (مثال صحیح: 10.1145/2939672.2939785).");
    }
  }

  private static void ValidateUploadedFile(FileUploadPayload file, string label, List<string> errors)
  {
    if (string.IsNullOrWhiteSpace(file.OriginalFileName) || !IsAllowedExtension(file.OriginalFileName))
    {
      errors.Add($"فرمت {label} غیرمجاز است. فقط فایل‌های .pdf و .docx مجاز هستند.");
    }

    if (file.SizeBytes <= 0)
    {
      errors.Add($"{label} خالی یا نامعتبر است.");
    }
    else if (file.SizeBytes > MaxFileSizeBytes)
    {
      errors.Add($"حجم {label} نباید بیشتر از ۲۰ مگابایت باشد.");
    }
  }

  private static bool IsValidEmail(string email)
  {
    if (string.IsNullOrWhiteSpace(email) || email.Length > 150 || !EmailShapeRegex.IsMatch(email))
    {
      return false;
    }

    return MailAddress.TryCreate(email, out var address)
           && string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase);
  }

  private static void ThrowIfAny(List<string> errors)
  {
    if (errors.Count > 0)
    {
      throw AppException.BadRequest("اعتبارسنجی اطلاعات با خطا مواجه شد.", errors);
    }
  }
}