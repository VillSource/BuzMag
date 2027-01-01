namespace Villsource.BuzMag.Leave.Domain.ValueObjects;

public readonly record struct TenureRange
{
    private TenureRange(TenureMonths minMonths, TenureMonths? maxMonths)
    {
        MinMonths = minMonths;
        MaxMonths = maxMonths;
    }

    public TenureMonths MinMonths { get; }
    public TenureMonths? MaxMonths { get; }

    public static TenureRange Create(int minMonths, int? maxMonths = null)
    {
        TenureMonths min = TenureMonths.From(minMonths);
        if (maxMonths is not null && maxMonths < minMonths)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxMonths),
                "MaxTenureMonths cannot be less than MinTenureMonths.");
        }

        TenureMonths? max = maxMonths.HasValue ? TenureMonths.From(maxMonths.Value) : null;
        return new TenureRange(min, max);
    }

    public bool OverlapsWith(TenureRange other)
    {
        int thisMax = MaxMonths?.Value ?? int.MaxValue;
        int otherMax = other.MaxMonths?.Value ?? int.MaxValue;
        return MinMonths.Value <= otherMax && other.MinMonths.Value <= thisMax;
    }
}
