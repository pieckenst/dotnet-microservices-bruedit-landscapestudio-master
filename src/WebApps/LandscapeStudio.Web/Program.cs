using Common.Logging;
using LandscapeStudio.Web.Filters;
using LandscapeStudio.Web.Services;
using Microsoft.AspNetCore.Localization;
using Serilog;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog(SeriLogger.Configure);
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<SessionAuthorizationFilter>();
    options.Filters.Add<LocalizedValidationFilter>();
});
builder.Services.AddSingleton<IUiTextLocalizer, UiTextLocalizer>();
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var supportedCultures = new[] { new CultureInfo("en"), new CultureInfo("ru"), new CultureInfo("be") };
    options.DefaultRequestCulture = new RequestCulture("en");
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
    options.RequestCultureProviders =
    [
        new CookieRequestCultureProvider(),
        new AcceptLanguageHeaderRequestCultureProvider()
    ];
});
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".LandscapeStudio.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.IdleTimeout = TimeSpan.FromHours(8);
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient<LandscapeApiClient>((services, client) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var gateway = configuration["Gateway:BaseUrl"] ?? "http://localhost:8010/";
    if (!gateway.EndsWith("/", StringComparison.Ordinal)) gateway += "/";
    client.BaseAddress = new Uri(gateway, UriKind.Absolute);
    client.Timeout = TimeSpan.FromSeconds(15);
});

var app = builder.Build();
app.UseLandscapeRequestLogging();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseStaticFiles();
app.UseRequestLocalization();
app.UseRouting();
app.UseSession();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapGet("/health", () => Results.Ok(new { service = "Landscape Studio MVC", status = "healthy" }));
app.Run();

public partial class Program { }
