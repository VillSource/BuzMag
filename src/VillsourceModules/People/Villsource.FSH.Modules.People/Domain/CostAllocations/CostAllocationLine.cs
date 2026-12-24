using FSH.Framework.Core.Domain;
using Villsource.FSH.Modules.People.Domain.Persons;

namespace Villsource.FSH.Modules.People.Domain.CostAllocations;

public sealed partial class CostAllocationLine : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private CostAllocationLine() { }

    public Guid ScheduleId { get; private set; }
    public string CostCenterRefId { get; private set; } = default!;
    public string CostCenterCode { get; private set; } = default!;
    public decimal Percentage { get; private set; }

    internal static CostAllocationLine Create(
        Guid scheduleId,
        string costCenterRefId,
        string costCenterCode,
        decimal percentage) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            ScheduleId = scheduleId,
            CostCenterRefId = costCenterRefId.Trim(),
            CostCenterCode = PersonRules.NormalizeRequiredText(costCenterCode, nameof(costCenterCode), CostAllocationRules.MaxCodeLength),
            Percentage = decimal.Round(percentage, 2)
        };
}
