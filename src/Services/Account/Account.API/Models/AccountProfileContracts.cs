using System.ComponentModel.DataAnnotations;
using Account.Domain.Entities;

namespace Account.API.Models;

public sealed record UpdateAccountProfileRequest(
    [param: Required, StringLength(120, MinimumLength = 1)] string DisplayName,
    [param: StringLength(80)] string? FirstName,
    [param: StringLength(80)] string? LastName,
    [param: EmailAddress, StringLength(254)] string? Email,
    [param: Phone, StringLength(40)] string? PhoneNumber,
    [param: StringLength(160)] string? CompanyName);

public sealed record AccountProfileDto(
    Guid UserId, string DisplayName, string? FirstName, string? LastName,
    string? Email, string? PhoneNumber, string? CompanyName, DateTime CreatedDate, DateTime? UpdatedAtUtc)
{
    public static AccountProfileDto From(AccountProfile p) =>
        new(p.Id, p.DisplayName, p.FirstName, p.LastName, p.Email, p.PhoneNumber, p.CompanyName, p.CreatedDate, p.LastModifiedDate);
}

public sealed record UpdateAccountPreferenceRequest(
    [param: Required] string Theme,
    [param: Required] string Language,
    [param: Required, StringLength(80)] string TimeZone,
    bool EmailNotificationsEnabled,
    bool SmsNotificationsEnabled);

public sealed record AccountPreferenceDto(
    Guid UserId, string Theme, string Language, string TimeZone,
    bool EmailNotificationsEnabled, bool SmsNotificationsEnabled)
{
    public static AccountPreferenceDto From(AccountPreference p) =>
        new(p.Id, p.Theme, p.Language, p.TimeZone, p.EmailNotificationsEnabled, p.SmsNotificationsEnabled);
}

public sealed record AccountAddressRequest(
    [param: Required, StringLength(80, MinimumLength = 1)] string Label,
    [param: Required, StringLength(160, MinimumLength = 1)] string Line1,
    [param: StringLength(160)] string? Line2,
    [param: Required, StringLength(100, MinimumLength = 1)] string City,
    [param: StringLength(100)] string? Region,
    [param: StringLength(24)] string? PostalCode,
    [param: Required, StringLength(2, MinimumLength = 2)] string Country,
    bool IsDefault);

public sealed record AccountAddressDto(
    Guid Id, Guid UserId, string Label, string Line1, string? Line2, string City,
    string? Region, string? PostalCode, string Country, bool IsDefault, DateTime CreatedDate)
{
    public static AccountAddressDto From(AccountAddress a) =>
        new(a.Id, a.UserId, a.Label, a.Line1, a.Line2, a.City, a.Region, a.PostalCode, a.Country, a.IsDefault, a.CreatedDate);
}
