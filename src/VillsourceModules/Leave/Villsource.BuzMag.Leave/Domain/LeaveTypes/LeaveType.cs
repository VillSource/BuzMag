using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.Specs;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Domain.LeaveTypes;

public sealed partial class LeaveType : AggregateRoot<LeaveTypeId>, IAuditableEntity, ISoftDeletable
{
    private LeaveType() { }

    public LeaveTypeRefId ReferenceId { get; private set; }
    public LeaveCode Code { get; private set; }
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

    public LeaveTypeCapabilities Capabilities => new(
        IsPaid,
        AllowFullDay,
        AllowHalfDay,
        AllowHour,
        CountWeeklyOffAsLeave,
        CountPublicHolidayAsLeave,
        RequiresAttachment,
        AllowNegativeBalance,
        IsCompOff);

    public static LeaveType Create(CreateLeaveTypeSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(spec.Capabilities);

        var entity = new LeaveType
        {
            Id = LeaveTypeId.NewV7(),
            ReferenceId = LeaveTypeRefId.Next(),
            Code = spec.Code,
            Name = DomainText.Required(spec.Name, LeaveRules.MaxNameLength),
            InternationalName = DomainText.Optional(spec.InternationalName, LeaveRules.MaxNameLength),
            IsActive = true
        };

        entity.ApplyCapabilities(spec.Capabilities);
        return entity;
    }

    public void Update(UpdateLeaveTypeSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(spec.Capabilities);

        Name = DomainText.Required(spec.Name, LeaveRules.MaxNameLength);
        InternationalName = DomainText.Optional(spec.InternationalName, LeaveRules.MaxNameLength);
        ApplyCapabilities(spec.Capabilities);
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

    private void ApplyCapabilities(LeaveTypeCapabilities capabilities)
    {
        IsPaid = capabilities.IsPaid;
        AllowFullDay = capabilities.AllowFullDay;
        AllowHalfDay = capabilities.AllowHalfDay;
        AllowHour = capabilities.AllowHour;
        CountWeeklyOffAsLeave = capabilities.CountWeeklyOffAsLeave;
        CountPublicHolidayAsLeave = capabilities.CountPublicHolidayAsLeave;
        RequiresAttachment = capabilities.RequiresAttachment;
        AllowNegativeBalance = capabilities.AllowNegativeBalance;
        IsCompOff = capabilities.IsCompOff;
    }
}
