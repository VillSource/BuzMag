using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Domain.Requests;

public sealed class LeaveRequestDay : BaseEntity<LeaveRequestDayId>
{
    private LeaveRequestDay() { }

    public LeaveRequestId LeaveRequestId { get; private set; }
    public DateOnly LeaveDate { get; private set; }
    public LeaveDayPortion Portion { get; private set; } = LeaveDayPortion.FullDay;
    public LeaveUnits DeductedUnits { get; private set; } = LeaveUnits.Zero;
    public string ResolvedDayType { get; private set; } = default!;
    public ShiftDefinitionRefId? ShiftDefinitionRefId { get; private set; }
    public bool WasCounted { get; private set; }

    public static LeaveRequestDay Create(
        LeaveRequestId leaveRequestId,
        DateOnly leaveDate,
        LeaveDayPortion portion,
        LeaveUnits deductedUnits,
        string resolvedDayType,
        ShiftDefinitionRefId? shiftDefinitionRefId,
        bool wasCounted)
    {
        ArgumentNullException.ThrowIfNull(portion);

        return new LeaveRequestDay
        {
            Id = LeaveRequestDayId.NewV7(),
            LeaveRequestId = leaveRequestId,
            LeaveDate = leaveDate,
            Portion = portion,
            DeductedUnits = deductedUnits,
            ResolvedDayType = DomainText.Required(resolvedDayType, LeaveRules.MaxResolvedDayTypeLength),
            ShiftDefinitionRefId = shiftDefinitionRefId,
            WasCounted = wasCounted
        };
    }

    internal void Update(
        LeaveDayPortion portion,
        LeaveUnits deductedUnits,
        string resolvedDayType,
        ShiftDefinitionRefId? shiftDefinitionRefId,
        bool wasCounted)
    {
        ArgumentNullException.ThrowIfNull(portion);

        Portion = portion;
        DeductedUnits = deductedUnits;
        ResolvedDayType = DomainText.Required(resolvedDayType, LeaveRules.MaxResolvedDayTypeLength);
        ShiftDefinitionRefId = shiftDefinitionRefId;
        WasCounted = wasCounted;
    }
}
