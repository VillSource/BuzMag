using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Leave.Contracts.Constants;

namespace Villsource.BuzMag.Leave.Domain.Requests;

public sealed class LeaveRequestDay : BaseEntity<Guid>
{
    private LeaveRequestDay() { }

    public Guid LeaveRequestId { get; private set; }
    public DateOnly LeaveDate { get; private set; }
    public LeaveDayPortion Portion { get; private set; } = LeaveDayPortion.FullDay;
    public decimal DeductedUnits { get; private set; }
    public string ResolvedDayType { get; private set; } = default!;
    public string? ShiftDefinitionRefId { get; private set; }
    public bool WasCounted { get; private set; }

    public static LeaveRequestDay Create(
        Guid leaveRequestId,
        DateOnly leaveDate,
        LeaveDayPortion portion,
        decimal deductedUnits,
        string resolvedDayType,
        string? shiftDefinitionRefId,
        bool wasCounted)
    {
        if (leaveRequestId == Guid.Empty)
        {
            throw new ArgumentException("LeaveRequestId is required.", nameof(leaveRequestId));
        }

        ArgumentNullException.ThrowIfNull(portion);

        return new LeaveRequestDay
        {
            Id = Guid.CreateVersion7(),
            LeaveRequestId = leaveRequestId,
            LeaveDate = leaveDate,
            Portion = portion,
            DeductedUnits = deductedUnits,
            ResolvedDayType = LeaveRules.NormalizeRequiredText(resolvedDayType, nameof(resolvedDayType), LeaveRules.MaxResolvedDayTypeLength),
            ShiftDefinitionRefId = LeaveRules.NormalizeOptionalText(shiftDefinitionRefId, LeaveRules.MaxRefIdLength, nameof(shiftDefinitionRefId)),
            WasCounted = wasCounted
        };
    }

    internal void Update(
        LeaveDayPortion portion,
        decimal deductedUnits,
        string resolvedDayType,
        string? shiftDefinitionRefId,
        bool wasCounted)
    {
        ArgumentNullException.ThrowIfNull(portion);

        Portion = portion;
        DeductedUnits = deductedUnits;
        ResolvedDayType = LeaveRules.NormalizeRequiredText(resolvedDayType, nameof(resolvedDayType), LeaveRules.MaxResolvedDayTypeLength);
        ShiftDefinitionRefId = LeaveRules.NormalizeOptionalText(shiftDefinitionRefId, LeaveRules.MaxRefIdLength, nameof(shiftDefinitionRefId));
        WasCounted = wasCounted;
    }
}
