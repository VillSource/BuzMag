using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.MasterData.Contracts.Dtos.PaymentTerms;

namespace Villsource.BuzMag.MasterData.Contracts.v1.PaymentTerms;

public sealed record CreatePaymentTermCommand(
    string Code,
    string Name,
    string InternationalName,
    int NetDays = 0,
    bool EndOfMonth = false,
    int? CutoffDayOfMonth = null,
    decimal DiscountPercent = 0m,
    int DiscountDays = 0,
    bool IsCashOnDelivery = false,
    bool IsDefault = false,
    int SortOrder = 0,
    bool IsActive = true) : ICommand<string>;

public sealed record UpdatePaymentTermCommand(
    string Code,
    string Name,
    string InternationalName,
    int NetDays = 0,
    bool EndOfMonth = false,
    int? CutoffDayOfMonth = null,
    decimal DiscountPercent = 0m,
    int DiscountDays = 0,
    bool IsCashOnDelivery = false,
    int SortOrder = 0) : ICommand<string>;

public sealed record SetDefaultPaymentTermCommand(string Code) : ICommand<string>;
public sealed record ActivatePaymentTermCommand(string Code) : ICommand<string>;
public sealed record DeactivatePaymentTermCommand(string Code) : ICommand<string>;
public sealed record DeletePaymentTermCommand(string Code) : ICommand<string>;

public sealed record GetPaymentTermByCodeQuery(string Code) : IQuery<PaymentTermDto>;

public sealed record CalculatePaymentTermScheduleQuery(
    string PaymentTermCode,
    DateOnly DocumentDate,
    decimal? Amount = null) : IQuery<PaymentTermScheduleDto>;

public sealed record SearchPaymentTermsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    bool? IsCashOnDelivery = null,
    string? Keyword = null,
    bool? IsActive = null,
    string? Sort = null) : IQuery<PagedResponse<PaymentTermDto>>;
