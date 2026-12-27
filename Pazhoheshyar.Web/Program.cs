using System.Text.Json.Serialization;
using Pazhoheshyar.Web.Data;
using Pazhoheshyar.Web.Middlewares;
using Pazhoheshyar.Web.Models;
using Pazhoheshyar.Web.Services;
using Pazhoheshyar.Web.ViewModels;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// مخزن داده موقت سمت سرور (Singleton)
builder.Services.AddSingleton<IJsonDataStore, JsonDataStore>();

// لایه سرویس‌ها و منطق کسب‌وکار (Scoped)
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IArticleService, ArticleService>();
builder.Services.AddScoped<ICollaborationService, CollaborationService>();
builder.Services.AddScoped<IAdminService, AdminService>();

// نشست موقت برای شبیه‌سازی کاربر فعال در فاز ۳
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

// کانتکست کاربر جاری
builder.Services.AddScoped<CurrentUserContext>();

var app = builder.Build();

// مقداردهی اولیه فایل runtime-data.json هنگام بالا آمدن سرور
_ = app.Services.GetRequiredService<IJsonDataStore>();

// ترتیب اصلاح‌شده: لاگر بیرون از مدیریت خطا قرار می‌گیرد تا کد واقعی 403/404/500 را ثبت کند
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseRouting();
app.UseSession();
app.UseMiddleware<UserContextMiddleware>();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// مسیرهای کمکی فقط در محیط توسعه برای تست قوانین کسب‌وکار مرحله ۵
if (app.Environment.IsDevelopment())
{
    app.MapGet("/api/debug/whoami", (CurrentUserContext user) => Results.Ok(new
    {
        user.IsAuthenticated,
        user.IsBlocked,
        user.UserId,
        user.FullName,
        role = user.Role?.ToString(),
        user.AuthSource
    }));

    app.MapGet("/api/debug/error/{code:int}", (int code) =>
    {
        throw code switch
        {
            400 => AppException.BadRequest("ورودی آزمایشی نامعتبر است.", ["فیلد آزمایشی نباید خالی باشد."]),
            403 => AppException.Forbidden("شما مجوز دسترسی به این منبع را ندارید."),
            404 => AppException.NotFound("مورد درخواستی در سامانه یافت نشد."),
            409 => AppException.Conflict("این رکورد قبلاً ثبت شده است."),
            _ => new InvalidOperationException("SECRET_INTERNAL_ERROR_DO_NOT_LEAK")
        };
    });

    app.MapPost("/api/debug/articles", async (
        CreateArticleRequest req,
        IArticleService service,
        CurrentUserContext user) =>
    {
        var created = await service.CreateArticleAsync(req, user);
        return Results.Created($"/api/debug/articles/{created.Id}", created);
    });

    app.MapPost("/api/debug/articles/{articleId:int}/shares", (
        int articleId,
        ShareArticleRequest req,
        ICollaborationService service,
        CurrentUserContext user) =>
    {
        var share = service.ShareArticle(articleId, req, user);
        return Results.Created($"/api/debug/articles/{articleId}/shares/{share.Id}", share);
    });

    app.MapGet("/api/debug/articles/{articleId:int}/notes", (
        int articleId,
        ICollaborationService service,
        CurrentUserContext user) =>
        Results.Ok(service.GetMyNotes(articleId, user)));

    app.MapDelete("/api/debug/categories/{categoryId:int}", (
        int categoryId,
        IAdminService service,
        CurrentUserContext user) =>
    {
        service.DeleteCategory(categoryId, user);
        return Results.Ok(new { success = true, message = "دسته‌بندی حذف شد." });
    });

    app.MapPost("/api/debug/reset", (IAdminService service, CurrentUserContext user) =>
    {
        service.ResetDataToSeed(user);
        return Results.Ok(new { success = true, message = "داده‌ها به حالت اولیه بازنشانی شدند." });
    });
}

app.Run();