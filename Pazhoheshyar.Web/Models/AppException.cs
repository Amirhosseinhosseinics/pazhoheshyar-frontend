namespace Pazhoheshyar.Web.Models;

public class AppException : Exception
{
  public int StatusCode { get; }
  public IReadOnlyList<string> Errors { get; }

  public AppException(int statusCode, string message, IEnumerable<string>? errors = null)
      : base(message)
  {
    StatusCode = statusCode;
    Errors = errors?.ToList() ?? [];
  }

  public static AppException BadRequest(string message, IEnumerable<string>? errors = null)
      => new(400, message, errors);

  public static AppException Unauthorized(string message = "ابتدا وارد حساب کاربری خود شوید.")
      => new(401, message);

  public static AppException Forbidden(string message = "شما مجوز انجام این عملیات یا دسترسی به این بخش را ندارید.")
      => new(403, message);

  public static AppException NotFound(string message = "مورد درخواستی یافت نشد.")
      => new(404, message);

  public static AppException Conflict(string message, IEnumerable<string>? errors = null)
      => new(409, message, errors);
}