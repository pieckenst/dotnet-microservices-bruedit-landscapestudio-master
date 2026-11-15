using Microsoft.AspNetCore.Localization;

namespace LandscapeStudio.Web.Services;

public static class UiPreferenceCookies
{
    public const string ThemeCookieName = ".LandscapeStudio.Theme";

    public static readonly string[] SupportedLanguages = ["en", "ru", "be"];
    public static readonly string[] SupportedThemes = ["system", "light", "dark"];

    public static bool ApplyCulture(HttpContext context, string? language, bool force = false)
    {
        var normalized = Normalize(language, SupportedLanguages);
        if (normalized is null) return false;

        var cookieValue = CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(normalized));
        var changed = !string.Equals(
            context.Request.Cookies[CookieRequestCultureProvider.DefaultCookieName],
            cookieValue,
            StringComparison.Ordinal);
        if (!force && !changed) return false;

        context.Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            cookieValue,
            CreateCookieOptions(context));
        return changed;
    }

    public static bool ApplyTheme(HttpContext context, string? theme, bool force = false)
    {
        var normalized = Normalize(theme, SupportedThemes);
        if (normalized is null) return false;

        var changed = !string.Equals(
            context.Request.Cookies[ThemeCookieName],
            normalized,
            StringComparison.Ordinal);
        if (!force && !changed) return false;

        context.Response.Cookies.Append(ThemeCookieName, normalized, CreateCookieOptions(context));
        return changed;
    }

    public static string GetTheme(HttpContext context) =>
        Normalize(context.Request.Cookies[ThemeCookieName], SupportedThemes) ?? "system";

    private static string? Normalize(string? value, IReadOnlyCollection<string> supported) =>
        supported.FirstOrDefault(candidate => string.Equals(candidate, value, StringComparison.OrdinalIgnoreCase));

    private static CookieOptions CreateCookieOptions(HttpContext context) => new()
    {
        Expires = DateTimeOffset.UtcNow.AddYears(1),
        HttpOnly = true,
        IsEssential = true,
        SameSite = SameSiteMode.Lax,
        Secure = context.Request.IsHttps
    };
}
