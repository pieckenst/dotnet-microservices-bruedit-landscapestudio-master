using System.Text.Json;
using LandscapeStudio.Web.Models;
using LandscapeStudio.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LandscapeStudio.Web.Controllers;

public sealed class AuditController(LandscapeApiClient api, ILogger<AuditController> logger) : Controller
{
    public async Task<IActionResult> Index(
        DateTime? fromUtc, DateTime? toUtc, string? sourceService, [FromQuery(Name = "action")] string? eventAction,
        CancellationToken cancellationToken, [FromQuery] int page = 1, [FromQuery] int pageSize = 100)
    {
        var model = new AuditListViewModel
        {
            FromUtc = fromUtc,
            ToUtc = toUtc,
            SourceService = sourceService,
            Action = eventAction,
            Page = page,
            PageSize = pageSize
        };

        if (!ModelState.IsValid || pageSize is < 1 or > 100)
            return BadRequest("Invalid audit filters or page size.");
        var query = BuildQuery(fromUtc, toUtc, sourceService, eventAction, page, pageSize);
        try
        {
            var response = await api.GetAsync<AuditPage>("/AuditEvents" + query, cancellationToken);
            if (response.Items is null || response.Items.Any(item => item is null) ||
                response.Page != page || response.PageSize != pageSize || response.TotalCount < 0 ||
                response.TotalPages != (long)Math.Ceiling(response.TotalCount / (decimal)pageSize))
                throw new JsonException("The analytics service returned an invalid audit page.");
            model.Items = response.Items;
            model.TotalCount = response.TotalCount;
            model.TotalPages = response.TotalPages;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException or JsonException)
        {
            model.Error = exception.Message;
            logger.LogWarning(exception, "Audit event query failed.");
        }
        return View(model);
    }

    public async Task<IActionResult> Export(
        DateTime? fromUtc, DateTime? toUtc, string? sourceService, [FromQuery(Name = "action")] string? eventAction,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid) return BadRequest("Invalid audit filters.");
            var file = await api.GetFileAsync("/AuditEvents/export" + BuildQuery(fromUtc, toUtc, sourceService, eventAction), cancellationToken);
            return File(file.Content, file.ContentType, file.FileName);
        }
        catch (ApiException exception)
        {
            TempData["Error"] = exception.Message;
            return Redirect(Url.Action(nameof(Index)) + BuildQuery(fromUtc, toUtc, sourceService, eventAction));
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(exception, "Audit export failed due to service connectivity.");
            TempData["Error"] = "The audit service could not be reached.";
            return Redirect(Url.Action(nameof(Index)) + BuildQuery(fromUtc, toUtc, sourceService, eventAction));
        }
    }

    private static string BuildQuery(DateTime? fromUtc, DateTime? toUtc, string? sourceService, string? action, int page = 1, int pageSize = 100)
    {
        var parameters = new List<string> { $"page={page}", $"pageSize={pageSize}" };
        if (fromUtc.HasValue) parameters.Add("fromUtc=" + Uri.EscapeDataString(AsUtc(fromUtc.Value).ToString("O")));
        if (toUtc.HasValue) parameters.Add("toUtc=" + Uri.EscapeDataString(AsUtc(toUtc.Value).ToString("O")));
        if (!string.IsNullOrWhiteSpace(sourceService)) parameters.Add("sourceService=" + Uri.EscapeDataString(sourceService.Trim()));
        if (!string.IsNullOrWhiteSpace(action)) parameters.Add("action=" + Uri.EscapeDataString(action.Trim()));
        return "?" + string.Join("&", parameters);
    }

    private static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
