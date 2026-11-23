namespace Villsource.FSH.Modules.Employees.Domain.Employments;

internal static class EmploymentRules
{
    public const int MaxPositionCodeLength = 50;
    public const int MaxPositionTitleLength = 200;
    public const int MaxAssignmentTypeLength = 32;
    public const int MaxReasonLength = 500;
    public const decimal MinFtePercentage = 0.01m;
    public const decimal MaxFtePercentage = 100m;

    public static (DateTimeOffset NormalizedFrom, DateTimeOffset? NormalizedTo) NormalizeAndValidateValidity(
        DateTimeOffset effectiveFrom,
        DateTimeOffset? effectiveTo)
    {
        var utcFrom = effectiveFrom.ToUniversalTime();
        var utcTo = effectiveTo?.ToUniversalTime();

        if (utcTo.HasValue && utcTo.Value < utcFrom)
        {
            throw new ArgumentException("EffectiveTo cannot be earlier than EffectiveFrom.", nameof(effectiveTo));
        }

        return (utcFrom, utcTo);
    }

    public static void ValidateFte(decimal ftePercentage)
    {
        if (ftePercentage < MinFtePercentage || ftePercentage > MaxFtePercentage)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ftePercentage),
                $"FtePercentage must be between {MinFtePercentage} and {MaxFtePercentage}.");
        }
    }
}
