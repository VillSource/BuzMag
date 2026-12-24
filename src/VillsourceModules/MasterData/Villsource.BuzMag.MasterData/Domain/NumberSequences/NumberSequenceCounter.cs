using FSH.Framework.Core.Domain;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Domain.NumberSequences;

public sealed partial class NumberSequenceCounter : BaseEntity<Guid>, IAuditableEntity
{
    private NumberSequenceCounter() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public Guid RuleId { get; private set; }
    public NumberSequenceRule? Rule { get; }
    public string ScopeBucketKey { get; private set; } = "DEFAULT";
    public string PeriodBucketKey { get; private set; } = "GLOBAL";
    public long LastValue { get; private set; }
    public long AllocatedCount { get; private set; }
    public string? LastFormattedNumber { get; private set; }
    public DateTimeOffset LastGeneratedOnUtc { get; private set; }

    public static NumberSequenceCounter Create(
        Guid ruleId,
        string scopeBucketKey,
        string periodBucketKey,
        long lastValue,
        long allocatedCount,
        DateTimeOffset generatedOnUtc,
        string? lastFormattedNumber = null)
    {
        if (ruleId == Guid.Empty) throw new ArgumentException("RuleId cannot be empty.", nameof(ruleId));
        ArgumentException.ThrowIfNullOrWhiteSpace(scopeBucketKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(periodBucketKey);

        return new NumberSequenceCounter
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            RuleId = ruleId,
            ScopeBucketKey = scopeBucketKey.Trim(),
            PeriodBucketKey = periodBucketKey.Trim(),
            LastValue = lastValue,
            AllocatedCount = allocatedCount,
            LastFormattedNumber = lastFormattedNumber,
            LastGeneratedOnUtc = generatedOnUtc.ToUniversalTime()
        };
    }

    public void Advance(long delta, long count, DateTimeOffset generatedOnUtc, string? lastFormattedNumber = null)
    {
        LastValue += delta;
        AllocatedCount += count;
        LastGeneratedOnUtc = generatedOnUtc.ToUniversalTime();
        if (lastFormattedNumber is not null)
        {
            LastFormattedNumber = lastFormattedNumber;
        }
    }

    public void SetLastValue(long lastValue, DateTimeOffset updatedOnUtc)
    {
        if (lastValue < 0) throw new ArgumentOutOfRangeException(nameof(lastValue), "LastValue cannot be negative.");
        LastValue = lastValue;
        LastGeneratedOnUtc = updatedOnUtc.ToUniversalTime();
    }

    public void SetLastFormattedNumber(string formattedNumber)
    {
        LastFormattedNumber = formattedNumber;
    }
}
