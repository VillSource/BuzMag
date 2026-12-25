using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.MasterData.Contracts.v1.LookupOptions.Queries;

public sealed record GetCurrencyLookupOptionsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    string? Sort = null,
    bool? IsActive = null) : IRequest<PagedResponse<UnifiedOptionItemDto>>;

public sealed record GetCountryLookupOptionsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    string? Sort = null,
    bool? IsActive = null,
    string? Alpha2Code = null) : IRequest<PagedResponse<UnifiedOptionItemDto>>;

public sealed record GetRegionLookupOptionsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    string? Sort = null,
    bool? IsActive = null,
    string? CountryCode = null,
    string? ParentRegionCode = null,
    string? RegionType = null) : IRequest<PagedResponse<UnifiedOptionItemDto>>;

public sealed record GetLanguageLookupOptionsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    string? Sort = null,
    bool? IsActive = null,
    bool? IsRightToLeft = null) : IRequest<PagedResponse<UnifiedOptionItemDto>>;

public sealed record GetTimeZoneLookupOptionsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    string? Sort = null,
    bool? IsActive = null,
    string? CountryCode = null,
    bool? SupportsDaylightSaving = null,
    int? BaseUtcOffsetMinutes = null) : IRequest<PagedResponse<UnifiedOptionItemDto>>;

public sealed record GetUnitOfMeasureLookupOptionsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    string? Sort = null,
    bool? IsActive = null,
    string? Dimension = null,
    bool? IsBaseUnit = null) : IRequest<PagedResponse<UnifiedOptionItemDto>>;

public sealed record GetTaxCodeLookupOptionsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    string? Sort = null,
    bool? IsActive = null,
    string? TaxType = null,
    bool? IsInclusive = null,
    DateOnly? EffectiveOn = null) : IRequest<PagedResponse<UnifiedOptionItemDto>>;

public sealed record GetPaymentTermLookupOptionsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    string? Sort = null,
    bool? IsActive = null,
    bool? IsCashOnDelivery = null) : IRequest<PagedResponse<UnifiedOptionItemDto>>;

public sealed record GetPaymentMethodLookupOptionsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    string? Sort = null,
    bool? IsActive = null,
    string? Category = null,
    bool? RequiresBankAccount = null) : IRequest<PagedResponse<UnifiedOptionItemDto>>;

public sealed record GetNumberSequenceLookupOptionsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    string? Sort = null,
    bool? IsActive = null,
    string? DocumentTypeCode = null,
    string? LegalEntityRefId = null,
    string? ScopeCode = null,
    string? ResetPolicy = null) : IRequest<PagedResponse<UnifiedOptionItemDto>>;

public sealed record GetMasterDataDocumentTypeLookupOptionsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    string? Sort = null,
    string? ModuleName = null,
    bool? HasDefaultSequence = null) : IRequest<PagedResponse<UnifiedOptionItemDto>>;

public sealed record GetHolidayCalendarLookupOptionsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    string? Sort = null,
    bool? IsActive = null,
    string? CountryCode = null,
    bool? IsSystemTemplate = null) : IRequest<PagedResponse<UnifiedOptionItemDto>>;
