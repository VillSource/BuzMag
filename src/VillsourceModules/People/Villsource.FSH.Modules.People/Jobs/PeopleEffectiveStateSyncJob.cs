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
    private const int BatchSize = 200;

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
        var personCreatedKey = WorkforceActionType.PersonCreated.Key;
        var legalNameChangedKey = WorkforceActionType.LegalNameChanged.Key;

        int totalApplied = 0;

        while (true)
        {
            var dueTransactions = await dbContext.WorkforceTransactions
                .Where(t => t.LifecycleState == scheduledKey && t.EffectiveDateUtc <= nowUtc)
                .OrderBy(t => t.EffectiveDateUtc)
                .ThenBy(t => t.RecordedOnUtc)
                .Take(BatchSize)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            if (dueTransactions.Count == 0)
            {
                break;
            }

            // Only load Persons + NameHistory when name-change transactions are present in this batch.
            var nameChangePersonIds = dueTransactions
                .Where(t => t.ActionType == personCreatedKey || t.ActionType == legalNameChangedKey)
                .Select(t => t.PersonId)
                .Distinct()
                .ToArray();

            if (nameChangePersonIds.Length > 0)
            {
                var personsForNameSync = await dbContext.Persons
                    .Include(p => p.NameHistory)
                    .Where(p => nameChangePersonIds.Contains(p.Id))
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);

                foreach (var person in personsForNameSync)
                {
                    person.SyncCurrentDenormalizedNameAt(nowUtc);
                }
            }

            var wrIds = dueTransactions
                .Where(t => t.WorkRelationshipId.HasValue)
                .Select(t => t.WorkRelationshipId!.Value)
                .Distinct()
                .ToArray();

            if (wrIds.Length > 0)
            {
                var personRefById = dueTransactions
                    .GroupBy(t => t.PersonId)
                    .ToDictionary(g => g.Key, g => g.First().PersonRefId);

                var relationships = await dbContext.WorkRelationships
                    .Include(w => w.Periods)
                    .Where(w => wrIds.Contains(w.Id))
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);

                foreach (var wr in relationships)
                {
                    var personRef = personRefById.TryGetValue(wr.PersonId, out var r) ? r : string.Empty;
                    wr.SyncCurrentStatusAt(nowUtc, personRef);
                }
            }

            foreach (var tx in dueTransactions)
            {
                tx.MarkApplied();
            }

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            totalApplied += dueTransactions.Count;

            if (dueTransactions.Count < BatchSize)
            {
                break;
            }

            dbContext.ChangeTracker.Clear();
        }

        if (totalApplied > 0)
        {
            LogAppliedDueTransactions(totalApplied);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "PeopleEffectiveStateSyncJob applied {Count} due scheduled workforce transaction(s).")]
    private partial void LogAppliedDueTransactions(int count);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Skipped background job schedule for {EffectiveDateUtc}: {Reason}")]
    private partial void LogScheduleSkipped(DateTimeOffset effectiveDateUtc, string reason);
}
