namespace Villsource.BuzMag.Leave.Domain.ValueObjects;

public readonly record struct LeaveDateRange
{
    private LeaveDateRange(DateOnly startDate, DateOnly endDate)
    {
        StartDate = startDate;
        EndDate = endDate;
    }

    public DateOnly StartDate { get; }
    public DateOnly EndDate { get; }
    public PolicyYear PolicyYear => PolicyYear.FromDate(StartDate);

    public static LeaveDateRange Create(DateOnly startDate, DateOnly endDate)
    {
        if (endDate < startDate)
        {
            throw new ArgumentException("EndDate cannot be earlier than StartDate.", nameof(endDate));
        }

        return new LeaveDateRange(startDate, endDate);
    }
}
