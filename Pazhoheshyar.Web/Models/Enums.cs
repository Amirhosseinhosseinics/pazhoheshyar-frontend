namespace Pazhoheshyar.Web.Models;

public enum UserRole
{
    Researcher,
    Admin
}

public enum ReadingStatus
{
    ToRead,
    Reading,
    Completed
}

public static class DomainLabels
{
    public static string ToPersianLabel(this ReadingStatus status) => status switch
    {
        ReadingStatus.ToRead => "در صف مطالعه",
        ReadingStatus.Reading => "در حال مطالعه",
        ReadingStatus.Completed => "تمام شده",
        _ => status.ToString()
    };

    public static string ToPersianLabel(this UserRole role) => role switch
    {
        UserRole.Admin => "مدیر سیستم",
        UserRole.Researcher => "پژوهشگر",
        _ => role.ToString()
    };
}