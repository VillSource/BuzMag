using FSH.Framework.Jobs.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Data;

namespace Villsource.FSH.Modules.People.Jobs;

public interface IPeopleEffectiveStateSyncJob
{
    Task ExecuteAsync(CancellationToken cancellationToken = default);
    void TryScheduleAt(DateTimeOffset effectiveDateUtc);
}

public sealed partial class PeopleEffectiveStateSyncJob(
    PeopleDbContext dbContext,
    ILogger<PeopleEffectiveStateSyncJob> logger,
    IJobService? jobService = null) : IPeopleEffectiveStateSyncJob
{
    public void TryScheduleAt(DateTimeOffset effectiveDateUtc)
    {
        var utc = effectiveDateUtc.ToUniversalTime();
        if (jobService is null || utc <= DateTimeOffset.UtcNow)
        {
            return;
        }

        try
        {
            jobService.Schedule<IPeopleEffectiveStateSyncJob>(
                job => job.ExecuteAsync(CancellationToken.None),
                utc);
        }
#pragma warning disable CA1031 // Job scheduling is non-fatal when Hangfire storage is disabled in tests
        catch (Exception ex)
        {
            LogScheduleSkipped(utc, ex.Message);
        }
#pragma warning restore CA1031
    }

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTimeOffset.UtcNow;
        var scheduledKey = TransactionLifecycleState.Scheduled.Key;

        var dueTransactions = await dbContext.WorkforceTransactions
            .Where(t => t.LifecycleState == scheduledKey && t.EffectiveDateUtc <= nowUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (dueTransactions.Count == 0)
        {
            return;
        }

        var personIds = dueTransactions.Select(t => t.PersonId).Distinct().ToArray();
        var persons = await dbContext.Persons
            .Include(p => p.NameHistory)
            .Where(p => personIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken)
            .ConfigureAwait(false);

        foreach (var person in persons.Values)
        {
            person.SyncCurrentDenormalizedNameAt(nowUtc);
        }

        var wrIds = dueTransactions
            .Where(t => t.WorkRelationshipId.HasValue)
            .Select(t => t.WorkRelationshipId!.Value)
            .Distinct()
            .ToArray();

        if (wrIds.Length > 0)
        {
            var relationships = await dbContext.WorkRelationships
                .Include(w => w.Periods)
                .Where(w => wrIds.Contains(w.Id))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            foreach (var wr in relationships)
            {
                var personRef = persons.TryGetValue(wr.PersonId, out var p) ? p.ReferenceId : string.Empty;
                wr.SyncCurrentStatusAt(nowUtc, personRef);
            }
        }

        foreach (var tx in dueTransactions)
        {
            tx.MarkApplied();
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        LogAppliedDueTransactions(dueTransactions.Count);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "PeopleEffectiveStateSyncJob applied {Count} due scheduled workforce transaction(s).")]
    private partial void LogAppliedDueTransactions(int count);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Skipped background job schedule for {EffectiveDateUtc}: {Reason}")]
    private partial void LogScheduleSkipped(DateTimeOffset effectiveDateUtc, string reason);
}
