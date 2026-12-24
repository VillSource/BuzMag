namespace Villsource.BuzMag.MasterData.Contracts.Dtos.PaymentMethods;

public sealed record PaymentMethodDto(
    string Code,
    string Name,
    string InternationalName,
    string Category,
    bool RequiresBankAccount,
    bool RequiresReferenceNumber,
    bool RequiresChequeDate,
    decimal SurchargePercent,
    bool IsDefault,
    int SortOrder,
    bool IsSystemSeeded,
    bool IsActive);
