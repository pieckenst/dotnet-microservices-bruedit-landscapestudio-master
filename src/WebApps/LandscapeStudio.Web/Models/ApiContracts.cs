using System.Text.Json;

namespace LandscapeStudio.Web.Models;

public sealed record ApiPage<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, int TotalPages);

public sealed record AuthResponse(
    string? AccessToken, string TokenType, DateTime ExpiresAtUtc, bool RequiresPasswordChange,
    string? PasswordChangeToken, JsonElement User);

public sealed record IdentityUserSummary(Guid Id, string UserName, string Role, bool IsActive);



public sealed record CreateClientRequest(string DisplayName, string? Email, string? Phone, string? BillingAddress);
public sealed record CreateLandPlotRequest(string Name, string Address, decimal AreaSquareMetres, string? SoilType, string? Notes);

public sealed class ClientsIndexViewModel
{
    public IReadOnlyList<ClientDto> Items { get; set; } = Array.Empty<ClientDto>();
    public string? Error { get; set; }
}

public sealed class CreateClientViewModel
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(160, MinimumLength = 1)]
    public string DisplayName { get; set; } = string.Empty;
    [System.ComponentModel.DataAnnotations.EmailAddress, System.ComponentModel.DataAnnotations.StringLength(254)]
    public string? Email { get; set; }
    [System.ComponentModel.DataAnnotations.Phone, System.ComponentModel.DataAnnotations.StringLength(40)]
    public string? Phone { get; set; }
    [System.ComponentModel.DataAnnotations.StringLength(400)]
    public string? BillingAddress { get; set; }
}

public sealed class LandPlotsIndexViewModel
{
    public IReadOnlyList<LandPlotDto> Items { get; set; } = Array.Empty<LandPlotDto>();
    public string? Error { get; set; }
}

public sealed class CreateLandPlotViewModel
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(160, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(300, MinimumLength = 1)]
    public string Address { get; set; } = string.Empty;
    [System.ComponentModel.DataAnnotations.Range(typeof(decimal), "0.01", "1000000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal AreaSquareMetres { get; set; }
    [System.ComponentModel.DataAnnotations.StringLength(100)]
    public string? SoilType { get; set; }
    [System.ComponentModel.DataAnnotations.StringLength(2000)]
    public string? Notes { get; set; }
}

public sealed record EstimateLineItemDto(
    Guid Id, JsonElement ItemType, string Description, decimal Quantity, string UnitSymbol,
    decimal UnitPrice, decimal? UnitCost, Guid? CatalogItemId, decimal LineTotal, decimal? LineCost);

public sealed record EstimateDto(
    Guid Id, Guid ProjectId, string Version, string Notes, JsonElement Status, DateTime? SubmittedAtUtc,
    DateTime? ApprovedAtUtc, decimal EstimatedTotal, decimal? EstimatedCost,
    IReadOnlyList<EstimateLineItemDto> LineItems, DateTime CreatedDate, DateTime? LastModifiedDate);

public sealed record CreateEstimateRequest(Guid ProjectId, string Version, string Notes);

public sealed record AddEstimateLineItemRequest(
    int ItemType, string Description, decimal Quantity, string UnitSymbol,
    decimal UnitPrice, decimal? UnitCost, Guid? CatalogItemId);

public sealed class EstimatesIndexViewModel
{
    public Guid? ProjectId { get; set; }
    public IReadOnlyList<LandscapeProjectDto> Projects { get; set; } = Array.Empty<LandscapeProjectDto>();
    public IReadOnlyList<EstimateDto> Estimates { get; set; } = Array.Empty<EstimateDto>();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public string? Error { get; set; }
}

public sealed class CreateEstimateViewModel
{
    public Guid ProjectId { get; set; }
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(40, MinimumLength = 1)]
    public string Version { get; set; } = "V1";
    [System.ComponentModel.DataAnnotations.StringLength(4000)]
    public string? Notes { get; set; }
    public IReadOnlyList<LandscapeProjectDto> Projects { get; set; } = Array.Empty<LandscapeProjectDto>();
}

public sealed record EstimateCatalogItemOption(
    Guid Id, int ItemType, string Name, string Description, string UnitSymbol, decimal UnitPrice);

public sealed class EstimateDetailsViewModel
{
    public EstimateDto? Estimate { get; set; }
    public LandscapeProjectDto? Project { get; set; }
    public IReadOnlyList<EstimateCatalogItemOption> CatalogItems { get; set; } = Array.Empty<EstimateCatalogItemOption>();
    public string? CatalogError { get; set; }
    public AddEstimateLineItemViewModel NewLineItem { get; set; } = new();
    public string? Error { get; set; }
}

public sealed class AddEstimateLineItemViewModel
{
    public Guid EstimateId { get; set; }
    [System.ComponentModel.DataAnnotations.Range(0, 4)]
    public int ItemType { get; set; } = 1;
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(500, MinimumLength = 1)]
    public string Description { get; set; } = string.Empty;
    [System.ComponentModel.DataAnnotations.Range(typeof(decimal), "0.001", "1000000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal Quantity { get; set; } = 1;
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(24, MinimumLength = 1)]
    public string UnitSymbol { get; set; } = "pcs";
    [System.ComponentModel.DataAnnotations.Range(typeof(decimal), "0", "1000000000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal UnitPrice { get; set; }
    [System.ComponentModel.DataAnnotations.Range(typeof(decimal), "0", "1000000000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal? UnitCost { get; set; }
    public Guid? CatalogItemId { get; set; }

    public AddEstimateLineItemRequest ToRequest() =>
        new(ItemType, Description, Quantity, UnitSymbol, UnitPrice, UnitCost, CatalogItemId);
}

public sealed record AnalyticsCountViewModel(string Name, long Count);

public sealed record AnalyticsSummaryViewModel(
    DateTime FromUtc, DateTime ToUtc, long TotalEvents,
    IReadOnlyList<AnalyticsCountViewModel> ByService,
    IReadOnlyList<AnalyticsCountViewModel> ByAction);

public sealed record LandscapeProjectDto(
    Guid Id, string ProjectNumber, string Name, Guid ClientId, Guid LandPlotId, string Description,
    JsonElement Status, DateOnly? PlannedStartDate, DateOnly? PlannedEndDate,
    DateOnly? ActualStartDate, DateOnly? ActualEndDate, DateTime CreatedDate, DateTime? LastModifiedDate);

public sealed record ClientDto(
    Guid Id, string DisplayName, string? Email, string? Phone,
    string? BillingAddress, bool IsArchived, DateTime CreatedDate, DateTime? LastModifiedDate);

public sealed record LandPlotDto(
    Guid Id, string Name, string Address, decimal AreaSquareMetres,
    string? SoilType, string? Notes, bool IsArchived, DateTime CreatedDate, DateTime? LastModifiedDate);

public sealed record CreateProjectRequest(
    string ProjectNumber, string Name, Guid ClientId, Guid LandPlotId,
    string Description, DateOnly? PlannedStartDate, DateOnly? PlannedEndDate);

public sealed record AccountProfileDto(
    Guid UserId, string DisplayName, string? FirstName, string? LastName,
    string? Email, string? PhoneNumber, string? CompanyName, DateTime CreatedDate, DateTime? UpdatedAtUtc);

public sealed record AccountPreferenceDto(
    Guid UserId, string Theme, string Language, string TimeZone,
    bool EmailNotificationsEnabled, bool SmsNotificationsEnabled);


public sealed record AccountAddressDto(
    Guid Id, Guid UserId, string Label, string Line1, string? Line2, string City,
    string? Region, string? PostalCode, string Country, bool IsDefault, DateTime CreatedDate);

public sealed record AccountAddressRequest(
    string Label, string Line1, string? Line2, string City, string? Region,
    string? PostalCode, string Country, bool IsDefault);

public sealed class OperationItem
{
    public Dictionary<string, string> Values { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class OperationListViewModel
{
    public string Title { get; init; } = string.Empty;
    public string Resource { get; init; } = string.Empty;
    public IReadOnlyList<string> Columns { get; init; } = Array.Empty<string>();
    public IReadOnlyList<OperationItem> Items { get; init; } = Array.Empty<OperationItem>();
    public string? Error { get; init; }
}

public sealed record AuditRow(
    DateTime OccurredAtUtc, string SourceService, string Action, string EntityType,
    string? EntityId, string? ActorId, string? CorrelationId);

public sealed class AuditPage
{
    public required IReadOnlyList<AuditRow> Items { get; init; }
    public required int Page { get; init; }
    public required int PageSize { get; init; }
    public required long TotalCount { get; init; }
    public required int TotalPages { get; init; }
}

public sealed class AuditListViewModel
{
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
    public string? SourceService { get; set; }
    public string? Action { get; set; }
    public IReadOnlyList<AuditRow> Items { get; set; } = [];
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public long TotalCount { get; set; }
    public string? Error { get; set; }
}

public sealed class CreateProjectViewModel
{
    public string ProjectNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Guid ClientId { get; set; }
    public Guid LandPlotId { get; set; }
    public string? Description { get; set; }
    public DateOnly? PlannedStartDate { get; set; }
    public DateOnly? PlannedEndDate { get; set; }
    public IReadOnlyList<ClientDto> Clients { get; set; } = Array.Empty<ClientDto>();
    public IReadOnlyList<LandPlotDto> LandPlots { get; set; } = Array.Empty<LandPlotDto>();
}
