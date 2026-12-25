using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.MasterData.Contracts.Dtos.PaymentMethods;

namespace Villsource.BuzMag.MasterData.Contracts.v1.PaymentMethods;

public sealed record CreatePaymentMethodCommand(
    string Code,
    string Name,
    string InternationalName,
    string Category,
    bool RequiresBankAccount = false,
    bool RequiresReferenceNumber = false,
    bool RequiresChequeDate = false,
    decimal SurchargePercent = 0m,
    bool IsDefault = false,
    int SortOrder = 0,
    bool IsActive = true) : ICommand<string>;

public sealed record UpdatePaymentMethodCommand(
    string Code,
    string Name,
    string InternationalName,
    string Category,
    bool RequiresBankAccount = false,
    bool RequiresReferenceNumber = false,
    bool RequiresChequeDate = false,
    decimal SurchargePercent = 0m,
    int SortOrder = 0) : ICommand<string>;

public sealed record SetDefaultPaymentMethodCommand(string Code) : ICommand<string>;
public sealed record ActivatePaymentMethodCommand(string Code) : ICommand<string>;
public sealed record DeactivatePaymentMethodCommand(string Code) : ICommand<string>;
public sealed record DeletePaymentMethodCommand(string Code) : ICommand<string>;

public sealed record GetPaymentMethodByCodeQuery(string Code) : IQuery<PaymentMethodDto>;

public sealed record SearchPaymentMethodsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Category = null,
    bool? RequiresBankAccount = null,
    string? Keyword = null,
    bool? IsActive = null,
    string? Sort = null) : IQuery<PagedResponse<PaymentMethodDto>>;
