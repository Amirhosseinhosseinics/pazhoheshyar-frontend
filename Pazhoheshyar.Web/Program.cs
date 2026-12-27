using System.Text.Json.Serialization;
using Pazhoheshyar.Web.Data;
using Pazhoheshyar.Web.Middlewares;
using Pazhoheshyar.Web.Services;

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

// خط لوله پردازش درخواست (لاگر بیرون از مدیریت خطا تا کد وضعیت واقعی ثبت شود)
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

app.Run();