using Pazhoheshyar.Web.Data;
using Pazhoheshyar.Web.Middlewares;
using Pazhoheshyar.Web.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// مخزن داده موقت سمت سرور (Singleton)
builder.Services.AddSingleton<IJsonDataStore, JsonDataStore>();

// نشست موقت برای شبیه‌سازی کاربر فعال در فاز ۳
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

// کانتکست کاربر جاری (یک نمونه مجزا برای هر درخواست HTTP)
builder.Services.AddScoped<CurrentUserContext>();

var app = builder.Build();

// مقداردهی اولیه فایل runtime-data.json هنگام بالا آمدن سرور
_ = app.Services.GetRequiredService<IJsonDataStore>();

// ترتیب خط لوله درخواست‌ها (Pipeline)
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();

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

// مسیرهای کمکی فقط در محیط توسعه برای آزمایش میان‌افزارهای مرحله ۴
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
}

app.Run();