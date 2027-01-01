namespace Villsource.BuzMag.Leave.Domain.ValueObjects;

public readonly record struct CarryOverPolicy
{
    private CarryOverPolicy(LeaveUnits maxCarryOverDays, int? carryOverExpiryMonths)
    {
        MaxCarryOverDays = maxCarryOverDays;
        CarryOverExpiryMonths = carryOverExpiryMonths;
    }

    public LeaveUnits MaxCarryOverDays { get; }
    public int? CarryOverExpiryMonths { get; }

    public static CarryOverPolicy Create(decimal maxCarryOverDays, int? carryOverExpiryMonths = null)
    {
        if (maxCarryOverDays < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(maxCarryOverDays), "MaxCarryOverDays cannot be negative.");
        }

        if (carryOverExpiryMonths is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(carryOverExpiryMonths),
                "CarryOverExpiryMonths must be greater than zero when specified.");
        }

        return new CarryOverPolicy(LeaveUnits.From(maxCarryOverDays), carryOverExpiryMonths);
    }
}
