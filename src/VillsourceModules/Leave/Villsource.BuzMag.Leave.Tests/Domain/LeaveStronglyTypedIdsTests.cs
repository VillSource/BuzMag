using Shouldly;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.Tool.UniqueKey;
using Vogen;
using Xunit;

namespace Villsource.BuzMag.Leave.Tests.Domain;

public sealed class LeaveStronglyTypedIdsTests
{
    [Fact]
    public void Surrogate_Ids_Generate_NonEmpty_Version7_Guids_And_Reject_Empty()
    {
        LeaveTypeId typeId = LeaveTypeId.NewV7();
        LeavePolicyId policyId = LeavePolicyId.NewV7();
        LeaveRequestId requestId = LeaveRequestId.NewV7();
        LeaveBalanceId balanceId = LeaveBalanceId.NewV7();

        typeId.Value.ShouldNotBe(Guid.Empty);
        policyId.Value.ShouldNotBe(Guid.Empty);
        requestId.Value.ShouldNotBe(Guid.Empty);
        balanceId.Value.ShouldNotBe(Guid.Empty);

        Should.Throw<ValueObjectValidationException>(() => LeaveTypeId.From(Guid.Empty));
        Should.Throw<ValueObjectValidationException>(() => LeavePolicyId.From(Guid.Empty));
        Should.Throw<ValueObjectValidationException>(() => LeaveRequestId.From(Guid.Empty));
        Should.Throw<ValueObjectValidationException>(() => LeaveBalanceId.From(Guid.Empty));
    }

    [Fact]
    public void Entity_RefIds_Generate_Valid_Keys_Trim_Input_And_Enforce_KeySizes()
    {
        LeaveRequestRefId ref1 = LeaveRequestRefId.Next();
        LeaveRequestRefId ref2 = LeaveRequestRefId.Next();

        ref1.ShouldNotBe(ref2);
        ref1.Value.Length.ShouldBeLessThanOrEqualTo(VillsourceId.KeySizes);

        LeaveTypeRefId trimmed = LeaveTypeRefId.From($"  {ref1.Value}  ");
        trimmed.Value.ShouldBe(ref1.Value);

        Should.Throw<ValueObjectValidationException>(() => LeaveTypeRefId.From("   "));
        Should.Throw<ValueObjectValidationException>(() => LeaveTypeRefId.From(new string('X', VillsourceId.KeySizes + 1)));
    }

    [Fact]
    public void External_RefIds_Trim_Input_And_Enforce_Max_Length_64()
    {
        EmployeeRefId emp = EmployeeRefId.From("  EMP-001  ");
        BranchRefId branch = BranchRefId.From("  BR-HQ  ");
        ShiftDefinitionRefId shift = ShiftDefinitionRefId.From("  SHF-DAY  ");

        emp.Value.ShouldBe("EMP-001");
        branch.Value.ShouldBe("BR-HQ");
        shift.Value.ShouldBe("SHF-DAY");

        Should.Throw<ValueObjectValidationException>(() => EmployeeRefId.From(""));
        Should.Throw<ValueObjectValidationException>(() => EmployeeRefId.From(new string('E', 65)));
        Should.Throw<ValueObjectValidationException>(() => BranchRefId.From(new string('B', 65)));
        Should.Throw<ValueObjectValidationException>(() => ShiftDefinitionRefId.From(new string('S', 65)));
    }
}
