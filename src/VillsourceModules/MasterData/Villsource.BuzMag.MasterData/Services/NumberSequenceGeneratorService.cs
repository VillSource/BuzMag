using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using FSH.Framework.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.Dtos.NumberSequences;
using Villsource.BuzMag.MasterData.Contracts.Services;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.NumberSequences;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Services;

public sealed class NumberSequenceGeneratorService(
    MasterDataDbContext dbContext,
    TimeProvider? timeProvider = null) : INumberSequenceGeneratorService
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> InMemoryLocks = new(StringComparer.Ordinal);
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public async ValueTask<GeneratedDocumentNumberDto> GenerateNextAsync(
        NumberGenerationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var items = await GenerateBatchAsync(
            new NumberBatchGenerationRequest(
                DocumentTypeCode: request.DocumentTypeCode,
                Count: 1,
                ReferenceTimestamp: request.ReferenceTimestamp,
                LegalEntityRefId: request.LegalEntityRefId,
                LegalEntityCode: request.LegalEntityCode,
                ScopeCode: request.ScopeCode,
                SequenceRuleCode: request.SequenceRuleCode),
            cancellationToken).ConfigureAwait(false);

        return items[0];
    }

    public async ValueTask<IReadOnlyList<GeneratedDocumentNumberDto>> GenerateBatchAsync(
        NumberBatchGenerationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.DocumentTypeCode);

        if (request.Count is < 1 or > 1000)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "Batch count must be between 1 and 1000.");
        }

        DateTimeOffset nowUtc = _timeProvider.GetUtcNow();
        DateTimeOffset referenceTimestamp = (request.ReferenceTimestamp ?? nowUtc).ToUniversalTime();

        var rule = await ResolveRuleAsync(
            request.DocumentTypeCode,
            request.SequenceRuleCode,
            request.LegalEntityRefId,
            request.ScopeCode,
            referenceTimestamp,
            cancellationToken).ConfigureAwait(false);

        DateOnly localRefDate = SequencePeriodCalculator.ToLocalDate(referenceTimestamp, rule.TimeZoneId);
        DateOnly localToday = SequencePeriodCalculator.ToLocalDate(nowUtc, rule.TimeZoneId);

        if (!rule.AllowBackdatedGeneration && localRefDate < localToday)
        {
            throw new CustomException(
                $"Sequence rule '{rule.Code}' does not allow backdated number generation (requested {localRefDate:yyyy-MM-dd}, today {localToday:yyyy-MM-dd}).",
                [],
                HttpStatusCode.Conflict);
        }

        string scopeBucket = SequencePeriodCalculator.ComputeScopeBucketKey(
            rule.SeparateCounterPerScope,
            request.LegalEntityRefId ?? rule.LegalEntityRefId,
            request.LegalEntityCode ?? rule.LegalEntityCode,
            request.ScopeCode ?? rule.ScopeCode);

        string periodBucket = SequencePeriodCalculator.ComputePeriodBucketKey(
            rule.ResetPolicy,
            localRefDate,
            rule.FiscalYearStartMonth,
            rule.UseFiscalCalendarForSubPeriods,
            rule.ResetDayOfWeek);

        string effectiveLeCode = request.LegalEntityCode ?? rule.LegalEntityCode ?? string.Empty;
        string effectiveScopeCode = request.ScopeCode ?? rule.ScopeCode ?? string.Empty;
        char padChar = rule.PaddingChar.Length == 1 ? rule.PaddingChar[0] : '0';

        string FormatForSequence(long seqNum) => SequenceFormatTemplateCompiler.Render(
            rule.FormatTemplate,
            new SequenceRenderContext(
                DocumentTypeCode: rule.DocumentTypeCode,
                Prefix: rule.Prefix,
                Suffix: rule.Suffix,
                LegalEntityCode: effectiveLeCode,
                ScopeCode: effectiveScopeCode,
                LocalDate: localRefDate,
                FiscalYearStartMonth: rule.FiscalYearStartMonth,
                SequenceNumber: seqNum,
                PaddingLength: rule.PaddingLength,
                PaddingChar: padChar));

        long lastAllocatedValue = IsRelationalPostgres()
            ? await AllocatePostgresAtomicAsync(rule, scopeBucket, periodBucket, request.Count, nowUtc, FormatForSequence, cancellationToken).ConfigureAwait(false)
            : await AllocateInMemoryAsync(rule, scopeBucket, periodBucket, request.Count, nowUtc, FormatForSequence, cancellationToken).ConfigureAwait(false);

        long firstAllocatedValue = lastAllocatedValue - ((long)(request.Count - 1) * rule.IncrementBy);
        var results = new List<GeneratedDocumentNumberDto>(request.Count);

        for (int i = 0; i < request.Count; i++)
        {
            long seqNum = firstAllocatedValue + ((long)i * rule.IncrementBy);
            results.Add(new GeneratedDocumentNumberDto(
                FormattedNumber: FormatForSequence(seqNum),
                SequenceNumber: seqNum,
                SequenceRuleCode: rule.Code,
                DocumentTypeCode: rule.DocumentTypeCode,
                PeriodBucketKey: periodBucket,
                ScopeBucketKey: scopeBucket,
                LocalReferenceDate: localRefDate));
        }

        return results;
    }

    public async ValueTask<NumberSequencePreviewDto> PreviewAsync(
        NumberSequencePreviewRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.DocumentTypeCode);

        DateTimeOffset refTs = (request.ReferenceTimestamp ?? _timeProvider.GetUtcNow()).ToUniversalTime();

        string ruleCode = request.SequenceRuleCode?.Trim().ToUpperInvariant() ?? "PREVIEW";
        string docType = request.DocumentTypeCode.Trim().ToUpperInvariant();
        string formatTemplate;
        SequenceResetPolicy resetPolicy;
        int fiscalMonth;
        bool useFiscalSub;
        int resetDayOfWeek;
        string timeZoneId;
        string? prefix;
        string? suffix;
        long sampleSeq;
        int paddingLength;
        char padChar;
        bool separatePerScope;
        string? leRefId = request.LegalEntityRefId;
        string? leCode = request.LegalEntityCode;
        string? scopeCode = request.ScopeCode;

        if (!string.IsNullOrWhiteSpace(request.FormatTemplate))
        {
            SequenceFormatTemplateCompiler.ValidateTemplate(request.FormatTemplate);
            formatTemplate = request.FormatTemplate.Trim();
            resetPolicy = string.IsNullOrWhiteSpace(request.ResetPolicy)
                ? SequenceResetPolicy.Monthly
                : SequenceResetPolicy.FromKey(request.ResetPolicy);
            fiscalMonth = request.FiscalYearStartMonth ?? 1;
            useFiscalSub = request.UseFiscalCalendarForSubPeriods ?? false;
            resetDayOfWeek = request.ResetDayOfWeek ?? (int)DayOfWeek.Monday;
            timeZoneId = string.IsNullOrWhiteSpace(request.TimeZoneId) ? "Asia/Bangkok" : request.TimeZoneId.Trim();
            prefix = request.Prefix;
            suffix = request.Suffix;
            sampleSeq = request.SampleSequenceNumber ?? request.StartNumber ?? 1;
            paddingLength = request.PaddingLength ?? 4;
            padChar = string.IsNullOrEmpty(request.PaddingChar) ? '0' : request.PaddingChar[0];
            separatePerScope = true;
        }
        else
        {
            var rule = await ResolveRuleAsync(
                docType,
                request.SequenceRuleCode,
                request.LegalEntityRefId,
                request.ScopeCode,
                refTs,
                cancellationToken).ConfigureAwait(false);

            ruleCode = rule.Code;
            docType = rule.DocumentTypeCode;
            formatTemplate = rule.FormatTemplate;
            resetPolicy = rule.ResetPolicy;
            fiscalMonth = request.FiscalYearStartMonth ?? rule.FiscalYearStartMonth;
            useFiscalSub = request.UseFiscalCalendarForSubPeriods ?? rule.UseFiscalCalendarForSubPeriods;
            resetDayOfWeek = request.ResetDayOfWeek ?? rule.ResetDayOfWeek;
            timeZoneId = request.TimeZoneId ?? rule.TimeZoneId;
            prefix = request.Prefix ?? rule.Prefix;
            suffix = request.Suffix ?? rule.Suffix;
            sampleSeq = request.SampleSequenceNumber ?? rule.StartNumber;
            paddingLength = request.PaddingLength ?? rule.PaddingLength;
            if (!string.IsNullOrEmpty(request.PaddingChar))
            {
                padChar = request.PaddingChar[0];
            }
            else if (rule.PaddingChar.Length == 1)
            {
                padChar = rule.PaddingChar[0];
            }
            else
            {
                padChar = '0';
            }

            separatePerScope = rule.SeparateCounterPerScope;
            leRefId ??= rule.LegalEntityRefId;
            leCode ??= rule.LegalEntityCode;
            scopeCode ??= rule.ScopeCode;
        }

        DateOnly localDate = SequencePeriodCalculator.ToLocalDate(refTs, timeZoneId);
        string scopeBucket = SequencePeriodCalculator.ComputeScopeBucketKey(separatePerScope, leRefId, leCode, scopeCode);
        string periodBucket = SequencePeriodCalculator.ComputePeriodBucketKey(resetPolicy, localDate, fiscalMonth, useFiscalSub, resetDayOfWeek);

        string formatted = SequenceFormatTemplateCompiler.Render(
            formatTemplate,
            new SequenceRenderContext(
                DocumentTypeCode: docType,
                Prefix: prefix,
                Suffix: suffix,
                LegalEntityCode: leCode,
                ScopeCode: scopeCode,
                LocalDate: localDate,
                FiscalYearStartMonth: fiscalMonth,
                SequenceNumber: sampleSeq,
                PaddingLength: paddingLength,
                PaddingChar: padChar));

        return new NumberSequencePreviewDto(
            SequenceRuleCode: ruleCode,
            DocumentTypeCode: docType,
            FormatTemplate: formatTemplate,
            ResetPolicy: resetPolicy.Key,
            TimeZoneId: timeZoneId,
            ScopeBucketKey: scopeBucket,
            PeriodBucketKey: periodBucket,
            LocalReferenceDate: localDate,
            SampleSequenceNumber: sampleSeq,
            FormattedSample: formatted);
    }

    private async Task<NumberSequenceRule> ResolveRuleAsync(
        string documentTypeCode,
        string? sequenceRuleCode,
        string? legalEntityRefId,
        string? scopeCode,
        DateTimeOffset effectiveAtUtc,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(sequenceRuleCode))
        {
            string normalizedRuleCode = sequenceRuleCode.Trim().ToUpperInvariant();
            var rule = await dbContext.NumberSequenceRules
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Code == normalizedRuleCode, cancellationToken)
                .ConfigureAwait(false)
                ?? throw new NotFoundException($"Number sequence rule '{normalizedRuleCode}' was not found.");

            if (!rule.IsActive)
            {
                throw new InvalidOperationException($"Number sequence rule '{normalizedRuleCode}' is inactive.");
            }

            if (rule.ValidFrom.HasValue && effectiveAtUtc < rule.ValidFrom.Value)
            {
                throw new InvalidOperationException($"Number sequence rule '{normalizedRuleCode}' is not yet effective at {effectiveAtUtc:O}.");
            }

            if (rule.ValidTo.HasValue && effectiveAtUtc > rule.ValidTo.Value)
            {
                throw new InvalidOperationException($"Number sequence rule '{normalizedRuleCode}' expired at {rule.ValidTo.Value:O}.");
            }

            return rule;
        }

        string normalizedDocType = documentTypeCode.Trim().ToUpperInvariant();
        var candidates = await dbContext.NumberSequenceRules
            .AsNoTracking()
            .Where(r => r.DocumentTypeCode == normalizedDocType && r.IsActive)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var effectiveCandidates = candidates
            .Where(r => (!r.ValidFrom.HasValue || effectiveAtUtc >= r.ValidFrom.Value)
                     && (!r.ValidTo.HasValue || effectiveAtUtc <= r.ValidTo.Value))
            .Select(r => new { Rule = r, Score = r.ComputeSpecificityScore(legalEntityRefId, scopeCode) })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Rule.IsDefaultForDocumentType)
            .ThenBy(x => x.Rule.Code, StringComparer.Ordinal)
            .ToList();

        if (effectiveCandidates.Count == 0)
        {
            throw new NotFoundException(
                $"No active number sequence rule matched document type '{normalizedDocType}' (legalEntity='{legalEntityRefId}', scope='{scopeCode}').");
        }

        return effectiveCandidates[0].Rule;
    }

    private bool IsRelationalPostgres() =>
        dbContext.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>
    /// Allocates sequence numbers atomically on PostgreSQL using a dedicated pooled <see cref="NpgsqlConnection"/>
    /// wrapped in EF Core's configured execution strategy so it never contends with <see cref="MasterDataDbContext"/>'s
    /// active connection, transaction, or retrying execution strategy.
    /// </summary>
    private async Task<long> AllocatePostgresAtomicAsync(
        NumberSequenceRule rule,
        string scopeBucket,
        string periodBucket,
        int count,
        DateTimeOffset nowUtc,
        Func<long, string> formatSequence,
        CancellationToken cancellationToken)
    {
        string tenantId = dbContext.TenantInfo?.Id
            ?? throw new InvalidOperationException("Active tenant context is required for sequence generation.");

        string connectionString = dbContext.Database.GetConnectionString()
            ?? throw new InvalidOperationException("Database connection string is not configured for sequence generation.");

        long initialLastValue = rule.StartNumber + ((long)(count - 1) * rule.IncrementBy);
        long totalDelta = (long)count * rule.IncrementBy;

        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async ct =>
        {
            await using var conn = new NpgsqlConnection(connectionString);
            await conn.OpenAsync(ct).ConfigureAwait(false);

            await using var tx = await conn.BeginTransactionAsync(ct).ConfigureAwait(false);

            long returnedLastValue;
            await using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = $"""
                    INSERT INTO {MasterDataDbContext.Schema}."NumberSequenceCounters"
                        ("Id", "ReferenceId", "TenantId", "RuleId", "ScopeBucketKey", "PeriodBucketKey",
                         "LastValue", "AllocatedCount", "LastGeneratedOnUtc", "CreatedOnUtc", "CreatedBy")
                    VALUES
                        (@id, @refId, @tenantId, @ruleId, @scopeBucket, @periodBucket,
                         @initialLastValue, @count, @nowUtc, @nowUtc, 'system')
                    ON CONFLICT ("TenantId", "RuleId", "ScopeBucketKey", "PeriodBucketKey")
                    DO UPDATE SET
                        "LastValue" = {MasterDataDbContext.Schema}."NumberSequenceCounters"."LastValue" + @totalDelta,
                        "AllocatedCount" = {MasterDataDbContext.Schema}."NumberSequenceCounters"."AllocatedCount" + @count,
                        "LastGeneratedOnUtc" = @nowUtc
                    RETURNING "LastValue";
                    """;

                cmd.Parameters.AddWithValue("id", Guid.CreateVersion7());
                cmd.Parameters.AddWithValue("refId", VillsourceId.Key);
                cmd.Parameters.AddWithValue("tenantId", tenantId);
                cmd.Parameters.AddWithValue("ruleId", rule.Id);
                cmd.Parameters.AddWithValue("scopeBucket", scopeBucket);
                cmd.Parameters.AddWithValue("periodBucket", periodBucket);
                cmd.Parameters.AddWithValue("initialLastValue", initialLastValue);
                cmd.Parameters.AddWithValue("count", (long)count);
                cmd.Parameters.AddWithValue("totalDelta", totalDelta);
                cmd.Parameters.AddWithValue("nowUtc", nowUtc);

                object? scalar = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
                returnedLastValue = Convert.ToInt64(scalar, CultureInfo.InvariantCulture);
            }

            if (rule.MaxNumber.HasValue && returnedLastValue > rule.MaxNumber.Value
                && rule.OverflowPolicy == SequenceOverflowPolicy.Throw)
            {
                await tx.RollbackAsync(ct).ConfigureAwait(false);
                throw new CustomException(
                    $"Sequence rule '{rule.Code}' exceeded MaxNumber ({rule.MaxNumber.Value}) in bucket '{scopeBucket}/{periodBucket}'.",
                    [],
                    HttpStatusCode.Conflict);
            }

            string lastFormatted = formatSequence(returnedLastValue);
            await using (var updateCmd = conn.CreateCommand())
            {
                updateCmd.Transaction = tx;
                updateCmd.CommandText = $"""
                    UPDATE {MasterDataDbContext.Schema}."NumberSequenceCounters"
                    SET "LastFormattedNumber" = @lastFormatted
                    WHERE "TenantId" = @tenantId
                      AND "RuleId" = @ruleId
                      AND "ScopeBucketKey" = @scopeBucket
                      AND "PeriodBucketKey" = @periodBucket;
                    """;

                updateCmd.Parameters.AddWithValue("lastFormatted", lastFormatted);
                updateCmd.Parameters.AddWithValue("tenantId", tenantId);
                updateCmd.Parameters.AddWithValue("ruleId", rule.Id);
                updateCmd.Parameters.AddWithValue("scopeBucket", scopeBucket);
                updateCmd.Parameters.AddWithValue("periodBucket", periodBucket);

                await updateCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            }

            await tx.CommitAsync(ct).ConfigureAwait(false);
            return returnedLastValue;
        }, cancellationToken).ConfigureAwait(false);
    }

    private async Task<long> AllocateInMemoryAsync(
        NumberSequenceRule rule,
        string scopeBucket,
        string periodBucket,
        int count,
        DateTimeOffset nowUtc,
        Func<long, string> formatSequence,
        CancellationToken cancellationToken)
    {
        string tenantKey = dbContext.TenantInfo?.Id ?? "default";
        string lockKey = $"{tenantKey}:{rule.Id}:{scopeBucket}:{periodBucket}";
        var gate = InMemoryLocks.GetOrAdd(lockKey, static _ => new SemaphoreSlim(1, 1));

        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var counter = await dbContext.NumberSequenceCounters
                .FirstOrDefaultAsync(
                    c => c.RuleId == rule.Id && c.ScopeBucketKey == scopeBucket && c.PeriodBucketKey == periodBucket,
                    cancellationToken)
                .ConfigureAwait(false);

            long initialLastValue = rule.StartNumber + ((long)(count - 1) * rule.IncrementBy);
            long totalDelta = (long)count * rule.IncrementBy;

            if (counter is null)
            {
                if (rule.MaxNumber.HasValue && initialLastValue > rule.MaxNumber.Value
                    && rule.OverflowPolicy == SequenceOverflowPolicy.Throw)
                {
                    throw new CustomException(
                        $"Sequence rule '{rule.Code}' exceeded MaxNumber ({rule.MaxNumber.Value}) in bucket '{scopeBucket}/{periodBucket}'.",
                        [],
                        HttpStatusCode.Conflict);
                }

                counter = NumberSequenceCounter.Create(rule.Id, scopeBucket, periodBucket, initialLastValue, count, nowUtc);
                counter.SetLastFormattedNumber(formatSequence(initialLastValue));
                await dbContext.NumberSequenceCounters.AddAsync(counter, cancellationToken).ConfigureAwait(false);
                await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return initialLastValue;
            }

            long candidateLast = counter.LastValue + totalDelta;
            if (rule.MaxNumber.HasValue && candidateLast > rule.MaxNumber.Value
                && rule.OverflowPolicy == SequenceOverflowPolicy.Throw)
            {
                throw new CustomException(
                    $"Sequence rule '{rule.Code}' exceeded MaxNumber ({rule.MaxNumber.Value}) in bucket '{scopeBucket}/{periodBucket}'.",
                    [],
                    HttpStatusCode.Conflict);
            }

            counter.Advance(totalDelta, count, nowUtc);
            counter.SetLastFormattedNumber(formatSequence(counter.LastValue));
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return counter.LastValue;
        }
        finally
        {
            gate.Release();
        }
    }
}
