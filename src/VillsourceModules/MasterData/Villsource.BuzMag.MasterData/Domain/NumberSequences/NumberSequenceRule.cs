using FSH.Framework.Core.Domain;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Domain.Common;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Domain.NumberSequences;

public sealed partial class NumberSequenceRule : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private readonly List<NumberSequenceCounter> _counters = [];

    private NumberSequenceRule() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string InternationalName { get; private set; } = null!;
    public string DocumentTypeCode { get; private set; } = null!;
    public string? LegalEntityRefId { get; private set; }
    public string? LegalEntityCode { get; private set; }
    public string? ScopeCode { get; private set; }
    public string? Prefix { get; private set; }
    public string? Suffix { get; private set; }
    public string FormatTemplate { get; private set; } = null!;
    public SequenceResetPolicy ResetPolicy { get; private set; } = SequenceResetPolicy.Monthly;
    public int FiscalYearStartMonth { get; private set; } = 1;
    public bool UseFiscalCalendarForSubPeriods { get; private set; }
    public int ResetDayOfWeek { get; private set; } = (int)DayOfWeek.Monday;
    public string TimeZoneId { get; private set; } = "Asia/Bangkok";
    public long StartNumber { get; private set; } = 1;
    public int IncrementBy { get; private set; } = 1;
    public int PaddingLength { get; private set; } = 4;
    public string PaddingChar { get; private set; } = "0";
    public long? MaxNumber { get; private set; }
    public SequenceOverflowPolicy OverflowPolicy { get; private set; } = SequenceOverflowPolicy.Expand;
    public bool SeparateCounterPerScope { get; private set; } = true;
    public bool AllowBackdatedGeneration { get; private set; } = true;
    public bool IsDefaultForDocumentType { get; private set; }
    public DateTimeOffset? ValidFrom { get; private set; }
    public DateTimeOffset? ValidTo { get; private set; }
    public bool IsSystemSeeded { get; private set; }
    public bool IsActive { get; private set; } = true;
    public IReadOnlyCollection<NumberSequenceCounter> Counters => _counters.AsReadOnly();

    public static NumberSequenceRule Create(
        string code,
        string name,
        string internationalName,
        string documentTypeCode,
        string formatTemplate,
        SequenceResetPolicy resetPolicy,
        string? legalEntityRefId = null,
        string? legalEntityCode = null,
        string? scopeCode = null,
        string? prefix = null,
        string? suffix = null,
        int fiscalYearStartMonth = 1,
        bool useFiscalCalendarForSubPeriods = false,
        int resetDayOfWeek = (int)DayOfWeek.Monday,
        string timeZoneId = "Asia/Bangkok",
        long startNumber = 1,
        int incrementBy = 1,
        int paddingLength = 4,
        string paddingChar = "0",
        long? maxNumber = null,
        SequenceOverflowPolicy? overflowPolicy = null,
        bool separateCounterPerScope = true,
        bool allowBackdatedGeneration = true,
        bool isDefaultForDocumentType = false,
        DateTimeOffset? validFrom = null,
        DateTimeOffset? validTo = null,
        bool isSystemSeeded = false,
        bool isActive = true)
    {
        var normalizedCode = MasterDataCodeRules.NormalizeCode(code, nameof(code), 60);
        var normalizedDocType = MasterDataCodeRules.NormalizeCode(documentTypeCode, nameof(documentTypeCode), 30);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);
        ArgumentNullException.ThrowIfNull(resetPolicy);
        ArgumentException.ThrowIfNullOrWhiteSpace(formatTemplate);
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZoneId);

        ValidateConfiguration(
            formatTemplate,
            fiscalYearStartMonth,
            resetDayOfWeek,
            timeZoneId,
            startNumber,
            incrementBy,
            paddingLength,
            paddingChar,
            maxNumber,
            validFrom,
            validTo);

        return new NumberSequenceRule
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            Code = normalizedCode,
            Name = name.Trim(),
            InternationalName = internationalName.Trim(),
            DocumentTypeCode = normalizedDocType,
            LegalEntityRefId = MasterDataCodeRules.NormalizeOptional(legalEntityRefId),
            LegalEntityCode = MasterDataCodeRules.NormalizeOptionalUpper(legalEntityCode),
            ScopeCode = MasterDataCodeRules.NormalizeOptionalUpper(scopeCode),
            Prefix = MasterDataCodeRules.NormalizeOptional(prefix),
            Suffix = MasterDataCodeRules.NormalizeOptional(suffix),
            FormatTemplate = formatTemplate.Trim(),
            ResetPolicy = resetPolicy,
            FiscalYearStartMonth = fiscalYearStartMonth,
            UseFiscalCalendarForSubPeriods = useFiscalCalendarForSubPeriods,
            ResetDayOfWeek = resetDayOfWeek,
            TimeZoneId = timeZoneId.Trim(),
            StartNumber = startNumber,
            IncrementBy = incrementBy,
            PaddingLength = paddingLength,
            PaddingChar = paddingChar,
            MaxNumber = maxNumber,
            OverflowPolicy = overflowPolicy ?? SequenceOverflowPolicy.Expand,
            SeparateCounterPerScope = separateCounterPerScope,
            AllowBackdatedGeneration = allowBackdatedGeneration,
            IsDefaultForDocumentType = isDefaultForDocumentType,
            ValidFrom = validFrom?.ToUniversalTime(),
            ValidTo = validTo?.ToUniversalTime(),
            IsSystemSeeded = isSystemSeeded,
            IsActive = isActive
        };
    }

    public void Update(
        string name,
        string internationalName,
        string formatTemplate,
        SequenceResetPolicy resetPolicy,
        string? legalEntityRefId,
        string? legalEntityCode,
        string? scopeCode,
        string? prefix,
        string? suffix,
        int fiscalYearStartMonth,
        bool useFiscalCalendarForSubPeriods,
        int resetDayOfWeek,
        string timeZoneId,
        long startNumber,
        int incrementBy,
        int paddingLength,
        string paddingChar,
        long? maxNumber,
        SequenceOverflowPolicy overflowPolicy,
        bool separateCounterPerScope,
        bool allowBackdatedGeneration,
        bool isDefaultForDocumentType,
        DateTimeOffset? validFrom,
        DateTimeOffset? validTo)
    {
        EnsureNotDeleted();
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);
        ArgumentNullException.ThrowIfNull(resetPolicy);
        ArgumentException.ThrowIfNullOrWhiteSpace(formatTemplate);
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZoneId);
        ArgumentNullException.ThrowIfNull(overflowPolicy);

        ValidateConfiguration(
            formatTemplate,
            fiscalYearStartMonth,
            resetDayOfWeek,
            timeZoneId,
            startNumber,
            incrementBy,
            paddingLength,
            paddingChar,
            maxNumber,
            validFrom,
            validTo);

        Name = name.Trim();
        InternationalName = internationalName.Trim();
        LegalEntityRefId = MasterDataCodeRules.NormalizeOptional(legalEntityRefId);
        LegalEntityCode = MasterDataCodeRules.NormalizeOptionalUpper(legalEntityCode);
        ScopeCode = MasterDataCodeRules.NormalizeOptionalUpper(scopeCode);
        Prefix = MasterDataCodeRules.NormalizeOptional(prefix);
        Suffix = MasterDataCodeRules.NormalizeOptional(suffix);
        FormatTemplate = formatTemplate.Trim();
        ResetPolicy = resetPolicy;
        FiscalYearStartMonth = fiscalYearStartMonth;
        UseFiscalCalendarForSubPeriods = useFiscalCalendarForSubPeriods;
        ResetDayOfWeek = resetDayOfWeek;
        TimeZoneId = timeZoneId.Trim();
        StartNumber = startNumber;
        IncrementBy = incrementBy;
        PaddingLength = paddingLength;
        PaddingChar = paddingChar;
        MaxNumber = maxNumber;
        OverflowPolicy = overflowPolicy;
        SeparateCounterPerScope = separateCounterPerScope;
        AllowBackdatedGeneration = allowBackdatedGeneration;
        IsDefaultForDocumentType = isDefaultForDocumentType;
        ValidFrom = validFrom?.ToUniversalTime();
        ValidTo = validTo?.ToUniversalTime();
    }

    public int ComputeSpecificityScore(string? legalEntityRefId, string? scopeCode)
    {
        bool matchLe = !string.IsNullOrWhiteSpace(LegalEntityRefId)
            && string.Equals(LegalEntityRefId, legalEntityRefId?.Trim(), StringComparison.Ordinal);
        bool matchScope = !string.IsNullOrWhiteSpace(ScopeCode)
            && string.Equals(ScopeCode, scopeCode?.Trim(), StringComparison.OrdinalIgnoreCase);

        if (matchLe && matchScope) return 4;
        if (matchLe && ScopeCode is null) return 3;
        if (LegalEntityRefId is null && matchScope) return 2;
        if (LegalEntityRefId is null && ScopeCode is null && IsDefaultForDocumentType) return 1;
        return 0;
    }

    public void ClearDefaultForDocumentType()
    {
        EnsureNotDeleted();
        IsDefaultForDocumentType = false;
    }

    public void Activate()
    {
        EnsureNotDeleted();
        IsActive = true;
    }

    public void Deactivate()
    {
        EnsureNotDeleted();
        IsActive = false;
    }

    public void Delete(string? deletedBy = null)
    {
        if (IsDeleted) return;
        if (IsSystemSeeded)
        {
            throw new InvalidOperationException($"System-seeded sequence rule '{Code}' cannot be deleted. Deactivate it instead.");
        }

        IsDeleted = true;
        IsActive = false;
        DeletedOnUtc = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
    }

    private static void ValidateConfiguration(
        string formatTemplate,
        int fiscalYearStartMonth,
        int resetDayOfWeek,
        string timeZoneId,
        long startNumber,
        int incrementBy,
        int paddingLength,
        string paddingChar,
        long? maxNumber,
        DateTimeOffset? validFrom,
        DateTimeOffset? validTo)
    {
        SequenceFormatTemplateCompiler.ValidateTemplate(formatTemplate);
        _ = SequencePeriodCalculator.ResolveTimeZone(timeZoneId);

        if (fiscalYearStartMonth is < 1 or > 12)
        {
            throw new ArgumentOutOfRangeException(nameof(fiscalYearStartMonth), "FiscalYearStartMonth must be between 1 and 12.");
        }

        if (resetDayOfWeek is < 0 or > 6)
        {
            throw new ArgumentOutOfRangeException(nameof(resetDayOfWeek), "ResetDayOfWeek must be between 0 (Sunday) and 6 (Saturday).");
        }

        if (startNumber < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(startNumber), "StartNumber cannot be negative.");
        }

        if (incrementBy <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(incrementBy), "IncrementBy must be greater than zero.");
        }

        if (paddingLength is < 1 or > 16)
        {
            throw new ArgumentOutOfRangeException(nameof(paddingLength), "PaddingLength must be between 1 and 16.");
        }

        if (string.IsNullOrEmpty(paddingChar) || paddingChar.Length != 1)
        {
            throw new ArgumentException("PaddingChar must be a single character.", nameof(paddingChar));
        }

        if (maxNumber.HasValue && maxNumber.Value < startNumber)
        {
            throw new InvalidOperationException("MaxNumber must be greater than or equal to StartNumber.");
        }

        if (validFrom.HasValue && validTo.HasValue && validTo.Value < validFrom.Value)
        {
            throw new InvalidOperationException("ValidTo must be greater than or equal to ValidFrom.");
        }
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"NumberSequenceRule '{ReferenceId}' has already been deleted.");
        }
    }
}
