using FSH.Framework.Core.Domain;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Leave.Domain.LeaveTypes;

public sealed partial class LeaveType : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private LeaveType() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? InternationalName { get; private set; }
    public bool IsPaid { get; private set; }
    public bool AllowFullDay { get; private set; }
    public bool AllowHalfDay { get; private set; }
    public bool AllowHour { get; private set; }
    public bool CountWeeklyOffAsLeave { get; private set; }
    public bool CountPublicHolidayAsLeave { get; private set; }
    public bool RequiresAttachment { get; private set; }
    public bool AllowNegativeBalance { get; private set; }
    public bool IsCompOff { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static LeaveType Create(
        string code,
        string name,
        string? internationalName = null,
        bool isPaid = true,
        bool allowFullDay = true,
        bool allowHalfDay = false,
        bool allowHour = false,
        bool countWeeklyOffAsLeave = false,
        bool countPublicHolidayAsLeave = false,
        bool requiresAttachment = false,
        bool allowNegativeBalance = false,
        bool isCompOff = false)
    {
        return new LeaveType
        {
            Id = Guid.CreateVersion7(),
            Code = LeaveRules.NormalizeCode(code, nameof(code)),
            Name = LeaveRules.NormalizeRequiredText(name, nameof(name), LeaveRules.MaxNameLength),
            InternationalName = LeaveRules.NormalizeOptionalText(internationalName, LeaveRules.MaxNameLength, nameof(internationalName)),
            IsPaid = isPaid,
            AllowFullDay = allowFullDay,
            AllowHalfDay = allowHalfDay,
            AllowHour = allowHour,
            CountWeeklyOffAsLeave = countWeeklyOffAsLeave,
            CountPublicHolidayAsLeave = countPublicHolidayAsLeave,
            RequiresAttachment = requiresAttachment,
            AllowNegativeBalance = allowNegativeBalance,
            IsCompOff = isCompOff,
            IsActive = true
        };
    }

    public void Update(
        string name,
        string? internationalName,
        bool isPaid,
        bool allowFullDay,
        bool allowHalfDay,
        bool allowHour,
        bool countWeeklyOffAsLeave,
        bool countPublicHolidayAsLeave,
        bool requiresAttachment,
        bool allowNegativeBalance,
        bool isCompOff)
    {
        Name = LeaveRules.NormalizeRequiredText(name, nameof(name), LeaveRules.MaxNameLength);
        InternationalName = LeaveRules.NormalizeOptionalText(internationalName, LeaveRules.MaxNameLength, nameof(internationalName));
        IsPaid = isPaid;
        AllowFullDay = allowFullDay;
        AllowHalfDay = allowHalfDay;
        AllowHour = allowHour;
        CountWeeklyOffAsLeave = countWeeklyOffAsLeave;
        CountPublicHolidayAsLeave = countPublicHolidayAsLeave;
        RequiresAttachment = requiresAttachment;
        AllowNegativeBalance = allowNegativeBalance;
        IsCompOff = isCompOff;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    public void Delete(string? deletedBy)
    {
        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        IsActive = false;
        DeletedBy = deletedBy;
        DeletedOnUtc = DateTimeOffset.UtcNow;
    }
}
