using FSH.Framework.Core.Domain;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.TimeAttendance.Domain.Assignments;

public sealed partial class EmployeeScheduleAssignment : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private EmployeeScheduleAssignment() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public string EmployeeRefId { get; private set; } = default!;
    public Guid WorkScheduleTemplateId { get; private set; }
    public string? HolidayCalendarOverrideRefId { get; private set; }
    public DateOnly? CycleAnchorDate { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }

    public static EmployeeScheduleAssignment Create(
        string employeeRefId,
        Guid workScheduleTemplateId,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo = null,
        DateOnly? cycleAnchorDate = null,
        string? holidayCalendarOverrideRefId = null)
    {
        if (workScheduleTemplateId == Guid.Empty)
        {
            throw new ArgumentException("WorkScheduleTemplateId is required.", nameof(workScheduleTemplateId));
        }

        ValidateDateRange(effectiveFrom, effectiveTo);

        return new EmployeeScheduleAssignment
        {
            Id = Guid.CreateVersion7(),
            EmployeeRefId = TimeAttendanceRules.NormalizeRequiredText(employeeRefId, nameof(employeeRefId), TimeAttendanceRules.MaxRefIdLength),
            WorkScheduleTemplateId = workScheduleTemplateId,
            HolidayCalendarOverrideRefId = TimeAttendanceRules.NormalizeOptionalText(holidayCalendarOverrideRefId, TimeAttendanceRules.MaxRefIdLength, nameof(holidayCalendarOverrideRefId)),
            CycleAnchorDate = cycleAnchorDate,
            EffectiveFrom = effectiveFrom,
            EffectiveTo = effectiveTo
        };
    }

    public void Update(
        Guid workScheduleTemplateId,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        DateOnly? cycleAnchorDate,
        string? holidayCalendarOverrideRefId)
    {
        if (workScheduleTemplateId == Guid.Empty)
        {
            throw new ArgumentException("WorkScheduleTemplateId is required.", nameof(workScheduleTemplateId));
        }

        ValidateDateRange(effectiveFrom, effectiveTo);

        WorkScheduleTemplateId = workScheduleTemplateId;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        CycleAnchorDate = cycleAnchorDate;
        HolidayCalendarOverrideRefId = TimeAttendanceRules.NormalizeOptionalText(holidayCalendarOverrideRefId, TimeAttendanceRules.MaxRefIdLength, nameof(holidayCalendarOverrideRefId));
    }

    public void Delete(string? deletedBy)
    {
        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        DeletedBy = deletedBy;
        DeletedOnUtc = DateTimeOffset.UtcNow;
    }

    private static void ValidateDateRange(DateOnly effectiveFrom, DateOnly? effectiveTo)
    {
        if (effectiveTo is not null && effectiveTo.Value < effectiveFrom)
        {
            throw new ArgumentException("EffectiveTo must be greater than or equal to EffectiveFrom.", nameof(effectiveTo));
        }
    }
}
