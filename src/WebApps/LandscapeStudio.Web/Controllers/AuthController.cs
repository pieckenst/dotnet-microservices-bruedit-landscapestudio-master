using System.Text.Json;
using LandscapeStudio.Web.Models;
using LandscapeStudio.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LandscapeStudio.Web.Controllers;

public sealed class AuthController(LandscapeApiClient api, ILogger<AuthController> logger) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (!string.IsNullOrWhiteSpace(HttpContext.Session.GetString("password_change_token")))
            return RedirectToAction(nameof(ChangePassword));
        if (!string.IsNullOrWhiteSpace(HttpContext.Session.GetString("access_token")))
            return RedirectToAction("Index", "Home");

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var response = await api.PostAsync<LoginRequest, AuthResponse>(
                "/Auth/login", new LoginRequest(model.UserName, model.Password), includeToken: false, cancellationToken: cancellationToken);

            if (response.RequiresPasswordChange && !string.IsNullOrWhiteSpace(response.PasswordChangeToken))
            {
                HttpContext.Session.Clear();
                HttpContext.Session.SetString("password_change_token", response.PasswordChangeToken);
                HttpContext.Session.SetString("password_change_user", model.UserName);
                return RedirectToAction(nameof(ChangePassword));
            }

            if (string.IsNullOrWhiteSpace(response.AccessToken))
                throw new InvalidOperationException("Identity did not issue an access token.");
            HttpContext.Session.SetString("access_token", response.AccessToken);
            HttpContext.Session.SetString("token_expires_utc", response.ExpiresAtUtc.ToUniversalTime().ToString("O"));
            var userName = ReadUserProperty(response.User, "userName") ?? model.UserName;
            var role = ReadUserProperty(response.User, "role") ?? "User";
            HttpContext.Session.SetString("user_name", userName);
            HttpContext.Session.SetString("user_role", role);
            try
            {
                var preferences = await api.GetAsync<AccountPreferenceDto>("/Accounts/me/preferences", cancellationToken);
                UiPreferenceCookies.ApplyCulture(HttpContext, preferences.Language, force: true);
                UiPreferenceCookies.ApplyTheme(HttpContext, preferences.Theme, force: true);
            }
            catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
            {
                logger.LogWarning(exception, "UI preferences could not be restored during sign-in.");
            }
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);
            return RedirectToAction("Index", "Home");
        }
        catch (ApiException exception)
        {
            ModelState.AddModelError(string.Empty, exception.IsUnauthorized
                ? "The username or password was not accepted."
                : exception.Message);
            return View(model);
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "The API gateway cannot be reached. Start the services and verify the gateway URL.");
            return View(model);
        }
        catch (TaskCanceledException)
        {
            ModelState.AddModelError(string.Empty, "The API request timed out. Check that the gateway is running.");
            return View(model);
        }
    }

    [HttpGet]
    public IActionResult ChangePassword()
    {
        if (string.IsNullOrWhiteSpace(HttpContext.Session.GetString("password_change_token")))
            return RedirectToAction(nameof(Login));
        return View(new ChangePasswordViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model, CancellationToken cancellationToken)
    {
        var token = HttpContext.Session.GetString("password_change_token");
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToAction(nameof(Login));
        if (!ModelState.IsValid) return View(model);

        try
        {
            await api.PostAsync<ChangePasswordRequest, JsonElement>(
                "/Auth/change-password",
                new ChangePasswordRequest(token, model.NewPassword, model.ConfirmPassword),
                includeToken: false,
                cancellationToken: cancellationToken);
            HttpContext.Session.Clear();
            TempData["AuthMessage"] = "Password changed. Sign in with your new password.";
            return RedirectToAction(nameof(Login));
        }
        catch (ApiException exception)
        {
            ModelState.AddModelError(string.Empty, exception.IsUnauthorized
                ? "The password-change session expired. Sign in again with the temporary password."
                : exception.Message);
            if (exception.IsUnauthorized) HttpContext.Session.Clear();
            return View(model);
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "The API gateway cannot be reached.");
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction(nameof(Login));
    }

    private static string? ReadUserProperty(JsonElement user, string property) =>
        user.ValueKind == JsonValueKind.Object &&
        user.TryGetProperty(property, out var value) &&
        value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
