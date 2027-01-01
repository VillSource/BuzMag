using Shouldly;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Vogen;
using Xunit;

namespace Villsource.BuzMag.Leave.Tests.Domain;

public sealed class LeaveValueObjectsTests
{
    [Fact]
    public void LeaveCode_Normalizes_Trim_And_UpperCase()
    {
        LeaveCode code = LeaveCode.From("  annual-std  ");
        code.Value.ShouldBe("ANNUAL-STD");

        Should.Throw<ValueObjectValidationException>(() => LeaveCode.From("  "));
        Should.Throw<ValueObjectValidationException>(() => LeaveCode.From(new string('A', 51)));
    }

    [Fact]
    public void LeaveRequestNo_Generates_Expected_Format()
    {
        var date = new DateOnly(2027, 1, 15);
        LeaveRequestNo requestNo = LeaveRequestNo.Generate(date);

        requestNo.Value.ShouldStartWith("LV-20270115-");
        requestNo.Value.Length.ShouldBe("LV-20270115-".Length + 6);
    }

    [Fact]
    public void PolicyYear_And_Quantities_Enforce_Domain_Bounds()
    {
        PolicyYear.FromDate(new DateOnly(2027, 5, 1)).Value.ShouldBe(2027);
        Should.Throw<ValueObjectValidationException>(() => PolicyYear.From(1999));
        Should.Throw<ValueObjectValidationException>(() => PolicyYear.From(2101));

        LeaveUnits.From(1.23456m).Value.ShouldBe(1.2346m);
        Should.Throw<ValueObjectValidationException>(() => LeaveUnits.From(-0.01m));

        RequestedHours.From(4.5m).Value.ShouldBe(4.5m);
        Should.Throw<ValueObjectValidationException>(() => RequestedHours.From(0m));
        Should.Throw<ValueObjectValidationException>(() => RequestedHours.From(25m));
    }

    [Fact]
    public void LeaveDateRange_And_DurationSpec_Enforce_Invariants()
    {
        var start = new DateOnly(2027, 2, 10);
        var end = new DateOnly(2027, 2, 12);
        LeaveDateRange range = LeaveDateRange.Create(start, end);
        range.PolicyYear.Value.ShouldBe(2027);

        Should.Throw<ArgumentException>(() => LeaveDateRange.Create(end, start));

        LeaveDurationSpec full = LeaveDurationSpec.Create(LeaveDayPortion.FullDay);
        full.UnitType.ShouldBe(LeaveUnitType.FullDay);
        full.CalculateUnitsForCountedDay().Value.ShouldBe(1m);

        LeaveDurationSpec half = LeaveDurationSpec.Create(LeaveDayPortion.FirstHalf);
        half.UnitType.ShouldBe(LeaveUnitType.HalfDay);
        half.CalculateUnitsForCountedDay().Value.ShouldBe(0.5m);

        LeaveDurationSpec hours = LeaveDurationSpec.Create(LeaveDayPortion.Hours, 3.5m);
        hours.UnitType.ShouldBe(LeaveUnitType.Hour);
        hours.CalculateUnitsForCountedDay().Value.ShouldBe(3.5m);

        Should.Throw<ArgumentException>(() => LeaveDurationSpec.Create(LeaveDayPortion.Hours, null));
    }

    [Fact]
    public void CarryOverPolicy_And_TenureRange_Detect_Invalid_And_Overlapping_Values()
    {
        CarryOverPolicy carry = CarryOverPolicy.Create(5m, 3);
        carry.MaxCarryOverDays.Value.ShouldBe(5m);
        carry.CarryOverExpiryMonths.ShouldBe(3);

        Should.Throw<ArgumentOutOfRangeException>(() => CarryOverPolicy.Create(-1m));
        Should.Throw<ArgumentOutOfRangeException>(() => CarryOverPolicy.Create(5m, 0));

        TenureRange r1 = TenureRange.Create(0, 11);
        TenureRange r2 = TenureRange.Create(12, 35);
        TenureRange r3 = TenureRange.Create(10, 20);

        r1.OverlapsWith(r2).ShouldBeFalse();
        r1.OverlapsWith(r3).ShouldBeTrue();
        Should.Throw<ArgumentOutOfRangeException>(() => TenureRange.Create(12, 11));
    }
}
