namespace Villsource.FSH.Modules.People.Domain.PositionAssignments;

public static class PositionAssignmentRules
{
    public const int MaxCodeLength = 64;
    public const int MaxTitleLength = 200;
    public const int MaxReasonLength = 500;
    public const decimal MinFte = 0.01m;
    public const decimal MaxSingleSeatFte = 100.00m;
    public const decimal MaxCombinedWorkerFte = 200.00m;

    public static void ValidateFte(decimal ftePercentage)
    {
        if (ftePercentage < MinFte || ftePercentage > MaxSingleSeatFte)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ftePercentage),
                $"FtePercentage must be between {MinFte} and {MaxSingleSeatFte}.");
        }
    }

    public static (DateTimeOffset UtcFrom, DateTimeOffset? UtcTo) NormalizeAndValidateWindow(
        DateTimeOffset effectiveFrom,
        DateTimeOffset? effectiveTo)
    {
        var from = effectiveFrom.ToUniversalTime();
        var to = effectiveTo?.ToUniversalTime();

        if (to.HasValue && to.Value <= from)
        {
            throw new ArgumentException("EffectiveTo must be strictly after EffectiveFrom.", nameof(effectiveTo));
        }

        return (from, to);
    }

    public static bool WindowsOverlap(
        DateTimeOffset aFrom,
        DateTimeOffset? aTo,
        DateTimeOffset bFrom,
        DateTimeOffset? bTo) =>
        (!aTo.HasValue || bFrom < aTo.Value) && (!bTo.HasValue || aFrom < bTo.Value);
}
