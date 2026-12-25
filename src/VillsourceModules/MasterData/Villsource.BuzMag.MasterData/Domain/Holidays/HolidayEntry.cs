using FSH.Framework.Core.Domain;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Domain.Holidays;

public sealed partial class HolidayEntry : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private HolidayEntry() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public Guid HolidayCalendarId { get; private set; }
    public DateOnly HolidayDate { get; private set; }
    public int Year { get; private set; }
    public string Name { get; private set; } = default!;
    public string InternationalName { get; private set; } = default!;
    public HolidayType HolidayType { get; private set; } = HolidayType.National;
    public DateOnly? SubstituteForDate { get; private set; }
    public bool IsPaidByDefault { get; private set; } = true;

    public static HolidayEntry Create(
        Guid holidayCalendarId,
        DateOnly holidayDate,
        string name,
        string? internationalName,
        HolidayType holidayType,
        DateOnly? substituteForDate = null,
        bool isPaidByDefault = true)
    {
        if (holidayCalendarId == Guid.Empty)
        {
            throw new ArgumentException("HolidayCalendarId cannot be empty.", nameof(holidayCalendarId));
        }

        ArgumentNullException.ThrowIfNull(holidayType);
        var normalizedName = ValidateRequiredText(name, nameof(name), 200);
        var normalizedInternationalName = string.IsNullOrWhiteSpace(internationalName)
            ? normalizedName
            : ValidateRequiredText(internationalName, nameof(internationalName), 200);

        return new HolidayEntry
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            HolidayCalendarId = holidayCalendarId,
            HolidayDate = holidayDate,
            Year = holidayDate.Year,
            Name = normalizedName,
            InternationalName = normalizedInternationalName,
            HolidayType = holidayType,
            SubstituteForDate = substituteForDate,
            IsPaidByDefault = isPaidByDefault
        };
    }

    public void Update(
        string name,
        string? internationalName,
        HolidayType holidayType,
        DateOnly? substituteForDate = null,
        bool isPaidByDefault = true)
    {
        EnsureNotDeleted();
        ArgumentNullException.ThrowIfNull(holidayType);

        var normalizedName = ValidateRequiredText(name, nameof(name), 200);
        var normalizedInternationalName = string.IsNullOrWhiteSpace(internationalName)
            ? normalizedName
            : ValidateRequiredText(internationalName, nameof(internationalName), 200);

        Name = normalizedName;
        InternationalName = normalizedInternationalName;
        HolidayType = holidayType;
        SubstituteForDate = substituteForDate;
        IsPaidByDefault = isPaidByDefault;
    }

    public void Delete(string? deletedBy = null)
    {
        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        DeletedOnUtc = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
    }

    private static string ValidateRequiredText(string value, string paramName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value cannot be null or whitespace.", paramName);
        }
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"Value exceeds maximum length of {maxLength}.", paramName);
        }

        return trimmed;
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"HolidayEntry '{ReferenceId}' has already been deleted.");
        }
    }
}
