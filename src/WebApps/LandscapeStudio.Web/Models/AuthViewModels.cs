using System.ComponentModel.DataAnnotations;

namespace LandscapeStudio.Web.Models;

public sealed class LoginViewModel
{
    [Required, StringLength(80, MinimumLength = 3)]
    [Display(Name = "Username")]
    public string UserName { get; set; } = string.Empty;

    [Required, StringLength(256, MinimumLength = 1)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public sealed record ErrorViewModel(string RequestId)
{
    public bool ShowRequestId => !string.IsNullOrWhiteSpace(RequestId);
}

public sealed record LoginRequest(string UserName, string Password);

public sealed class ChangePasswordViewModel
{
    [Required, StringLength(256, MinimumLength = 12)]
    [DataType(DataType.Password)]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "The password confirmation does not match.")]
    [Display(Name = "Confirm new password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed record ChangePasswordRequest(string Token, string NewPassword, string ConfirmPassword);
