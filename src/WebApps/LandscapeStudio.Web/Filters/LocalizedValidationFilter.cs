using System.Globalization;
using System.Text.RegularExpressions;
using LandscapeStudio.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace LandscapeStudio.Web.Filters;

// Translate application errors just before rendering; never change validation
// decisions, field values, or upstream error details.
public sealed class LocalizedValidationFilter(IUiTextLocalizer text) : IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is not ViewResult view ||
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en") return;
        foreach (var entry in view.ViewData.ModelState)
        {
            var errors = entry.Value.Errors;
            for (var i = 0; i < errors.Count; i++)
            {
                var original = errors[i].ErrorMessage;
                if (string.IsNullOrEmpty(original)) continue;
                var translated = text[original];
                if (translated == original)
                    translated = TranslateFrameworkMessage(original);
                if (translated != original) errors[i] = new ModelError(translated);
            }
        }
    }

    private string TranslateFrameworkMessage(string message)
    {
        var patterns = new (string Pattern, string Key)[]
        {
            (@"^The (.+) field is required\.$", "Field {0} is required."),
            (@"^The field (.+) must be a string with a maximum length of (.+)\.$", "Field {0}: maximum length is {1}."),
            (@"^The field (.+) must be a string with a minimum length of (.+) and a maximum length of (.+)\.$", "Field {0}: length must be between {1} and {2}."),
            (@"^The field (.+) must be between (.+) and (.+)\.$", "Field {0}: value must be between {1} and {2}."),
            (@"^The (.+) field is not a valid e-mail address\.$", "Field {0}: invalid email address."),
            (@"^The (.+) field is not a valid phone number\.$", "Field {0}: invalid phone number."),
            (@"^The value '.*' is not valid for (.+)\.$", "Field {0}: invalid value."),
            (@"^The field (.+) must be a number\.$", "Field {0}: enter a number.")
        };
        foreach (var (pattern, key) in patterns)
        {
            var match = Regex.Match(message, pattern, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
            if (!match.Success) continue;
            var args = match.Groups.Cast<Group>().Skip(1).Select(g => (object)g.Value).ToArray();
            var field = Regex.Replace((string)args[0], "([a-z0-9])([A-Z])", "$1 $2");
            args[0] = text[field];
            return string.Format(CultureInfo.CurrentCulture, text[key], args);
        }
        return message;
    }

    public void OnResultExecuted(ResultExecutedContext context) { }
}
