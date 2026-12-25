using System.Net;
using FSH.Framework.Core.Domain;
using FSH.Framework.Core.Exceptions;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Leave.Domain.LeaveBalances;

public sealed partial class LeaveBalance : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private LeaveBalance() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public string EmployeeRefId { get; private set; } = default!;
    public Guid LeaveTypeId { get; private set; }
    public int PolicyYear { get; private set; }
    public decimal Entitled { get; private set; }
    public decimal CarriedOver { get; private set; }
    public decimal Used { get; private set; }
    public decimal Pending { get; private set; }
    public decimal Expired { get; private set; }
    public long Version { get; private set; }

    public decimal Available => Entitled + CarriedOver - Used - Pending - Expired;

    public static LeaveBalance Create(
        string employeeRefId,
        Guid leaveTypeId,
        int policyYear,
        decimal entitled = 0m,
        decimal carriedOver = 0m)
    {
        if (leaveTypeId == Guid.Empty)
        {
            throw new ArgumentException("LeaveTypeId is required.", nameof(leaveTypeId));
        }

        if (policyYear < 2000 || policyYear > 2100)
        {
            throw new ArgumentOutOfRangeException(nameof(policyYear), "PolicyYear must be between 2000 and 2100.");
        }

        return new LeaveBalance
        {
            Id = Guid.CreateVersion7(),
            EmployeeRefId = LeaveRules.NormalizeRequiredText(employeeRefId, nameof(employeeRefId), LeaveRules.MaxRefIdLength),
            LeaveTypeId = leaveTypeId,
            PolicyYear = policyYear,
            Entitled = entitled,
            CarriedOver = carriedOver,
            Used = 0m,
            Pending = 0m,
            Expired = 0m,
            Version = 1
        };
    }

    public void Reserve(decimal units, bool allowNegative)
    {
        ValidatePositiveUnits(units, nameof(units));

        if (!allowNegative && Available < units)
        {
            throw new CustomException(
                $"Insufficient leave balance. Available: {Available:0.####}, requested: {units:0.####}.",
                [],
                HttpStatusCode.UnprocessableEntity);
        }

        Pending += units;
        Version++;
    }

    public void Commit(decimal units)
    {
        ValidatePositiveUnits(units, nameof(units));

        Pending = Math.Max(0m, Pending - units);
        Used += units;
        Version++;
    }

    public void Release(decimal units)
    {
        ValidatePositiveUnits(units, nameof(units));

        Pending = Math.Max(0m, Pending - units);
        Version++;
    }

    public void RefundUsed(decimal units)
    {
        ValidatePositiveUnits(units, nameof(units));

        Used = Math.Max(0m, Used - units);
        Version++;
    }

    public void Accrue(decimal units)
    {
        ValidatePositiveUnits(units, nameof(units));

        Entitled += units;
        Version++;
    }

    public void CarryOver(decimal units)
    {
        ValidatePositiveUnits(units, nameof(units));

        CarriedOver += units;
        Version++;
    }

    public void Adjust(decimal deltaUnits, bool allowNegative)
    {
        if (deltaUnits == 0m)
        {
            return;
        }

        if (!allowNegative && Available + deltaUnits < 0m)
        {
            throw new CustomException(
                $"Adjustment would result in a negative balance. Available: {Available:0.####}, delta: {deltaUnits:0.####}.",
                [],
                HttpStatusCode.UnprocessableEntity);
        }

        Entitled += deltaUnits;
        Version++;
    }

    public void Expire(decimal units)
    {
        ValidatePositiveUnits(units, nameof(units));

        Expired += units;
        Version++;
    }

    internal void RestoreSnapshot(decimal used, decimal pending, long version)
    {
        Used = used;
        Pending = pending;
        Version = version;
    }

    private static void ValidatePositiveUnits(decimal units, string paramName)
    {
        if (units <= 0m)
        {
            throw new ArgumentOutOfRangeException(paramName, "Units must be greater than zero.");
        }
    }
}
