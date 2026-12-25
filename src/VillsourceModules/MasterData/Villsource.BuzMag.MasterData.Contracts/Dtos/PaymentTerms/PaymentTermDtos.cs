namespace Villsource.BuzMag.MasterData.Contracts.Dtos.PaymentTerms;

public sealed record PaymentTermDto(
    string Code,
    string Name,
    string InternationalName,
    int NetDays,
    bool EndOfMonth,
    int? CutoffDayOfMonth,
    decimal DiscountPercent,
    int DiscountDays,
    bool IsCashOnDelivery,
    bool IsDefault,
    int SortOrder,
    bool IsSystemSeeded,
    bool IsActive);

public sealed record PaymentTermScheduleDto(
    string PaymentTermCode,
    DateOnly DocumentDate,
    DateOnly DueDate,
    DateOnly? EarlyDiscountDueDate,
    decimal DiscountPercent,
    decimal? OriginalAmount,
    decimal? DiscountAmount,
    decimal? EarlyPaymentAmount);
