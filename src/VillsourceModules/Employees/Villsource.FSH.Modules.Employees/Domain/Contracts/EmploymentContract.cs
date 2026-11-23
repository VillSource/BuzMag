using FSH.Framework.Core.Domain;
using Villsource.FSH.Modules.Employees.Contracts.Constants;
using Villsource.FSH.Modules.Employees.Domain.Contracts.Events;
using Villsource.FSH.Modules.Employees.Domain.Employees;
using Villsource.FSH.Modules.Employees.Domain.Employments;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.Employees.Domain.Contracts;

public sealed partial class EmploymentContract : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private EmploymentContract() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public Guid EmployeeId { get; private set; }
    public Employee? Employee { get; }

    public Guid? EmploymentId { get; private set; }
    public Employment? Employment { get; }

    public string LegalEntityRefId { get; private set; } = default!;
    public string ContractNumber { get; private set; } = default!;
    public string ContractType { get; private set; } = global::Villsource.FSH.Modules.Employees.Contracts.Constants.ContractType.Permanent.Key;
    public string Status { get; private set; } = ContractStatus.Active.Key;

    public DateTimeOffset StartDate { get; private set; }
    public DateTimeOffset? EndDate { get; private set; }
    public DateTimeOffset? SignedDate { get; private set; }
    public int? ProbationDays { get; private set; }
    public int? NoticePeriodDays { get; private set; }

    public decimal? BaseSalary { get; private set; }
    public string? Currency { get; private set; }
    public string PayFrequency { get; private set; } = global::Villsource.FSH.Modules.Employees.Contracts.Constants.PayFrequency.Monthly.Key;

    public string? WorkSchedule { get; private set; }
    public string? WorkLocation { get; private set; }
    public string? DocumentFileRefId { get; private set; }
    public string? Notes { get; private set; }

    public DateTimeOffset? TerminationDate { get; private set; }
    public string? TerminationReason { get; private set; }
    public bool IsActive { get; private set; }

    public static EmploymentContract Create(
        Guid employeeId,
        string employeeRefId,
        string legalEntityRefId,
        string contractNumber,
        string contractType,
        DateTimeOffset startDate,
        Guid? employmentId = null,
        DateTimeOffset? endDate = null,
        DateTimeOffset? signedDate = null,
        int? probationDays = null,
        int? noticePeriodDays = null,
        decimal? baseSalary = null,
        string? currency = null,
        string? payFrequency = null,
        string? workSchedule = null,
        string? workLocation = null,
        string? documentFileRefId = null,
        string? notes = null,
        bool activateImmediately = true)
    {
        if (employeeId == Guid.Empty) throw new ArgumentException("EmployeeId cannot be empty.", nameof(employeeId));
        ArgumentException.ThrowIfNullOrWhiteSpace(employeeRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(legalEntityRefId);

        if (probationDays.HasValue && probationDays.Value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(probationDays), "ProbationDays cannot be negative.");
        }

        if (noticePeriodDays.HasValue && noticePeriodDays.Value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(noticePeriodDays), "NoticePeriodDays cannot be negative.");
        }

        var resolvedType = global::Villsource.FSH.Modules.Employees.Contracts.Constants.ContractType.FromKey(contractType);
        var resolvedPayFreq = string.IsNullOrWhiteSpace(payFrequency)
            ? global::Villsource.FSH.Modules.Employees.Contracts.Constants.PayFrequency.Monthly
            : global::Villsource.FSH.Modules.Employees.Contracts.Constants.PayFrequency.FromKey(payFrequency);

        var normalizedNumber = ContractRules.NormalizeAndValidateContractNumber(contractNumber);
        var (utcStart, utcEnd) = ContractRules.NormalizeAndValidateDates(resolvedType, startDate, endDate);
        var normalizedCurrency = ContractRules.NormalizeAndValidateCurrency(baseSalary, currency);
        var initialStatus = activateImmediately ? ContractStatus.Active : ContractStatus.Draft;

        var entity = new EmploymentContract
        {
            Id = Guid.CreateVersion7(),
            EmployeeId = employeeId,
            EmploymentId = employmentId,
            LegalEntityRefId = legalEntityRefId.Trim(),
            ContractNumber = normalizedNumber,
            ContractType = resolvedType.Key,
            Status = initialStatus.Key,
            StartDate = utcStart,
            EndDate = utcEnd,
            SignedDate = signedDate?.ToUniversalTime(),
            ProbationDays = probationDays,
            NoticePeriodDays = noticePeriodDays,
            BaseSalary = baseSalary,
            Currency = normalizedCurrency,
            PayFrequency = resolvedPayFreq.Key,
            WorkSchedule = EmployeeRules.NormalizeOptional(workSchedule),
            WorkLocation = EmployeeRules.NormalizeOptional(workLocation),
            DocumentFileRefId = EmployeeRules.NormalizeOptional(documentFileRefId),
            Notes = EmployeeRules.NormalizeOptional(notes),
            IsActive = activateImmediately
        };

        entity.AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new ContractCreatedDomainEvent(
                ContractId: entity.Id,
                ContractRefId: entity.ReferenceId,
                EmployeeId: entity.EmployeeId,
                EmployeeRefId: employeeRefId.Trim(),
                EmploymentId: entity.EmploymentId,
                ContractNumber: entity.ContractNumber,
                ContractType: entity.ContractType,
                Status: entity.Status,
                EventId: eventId,
                OccurredOnUtc: ts)));

        if (activateImmediately)
        {
            entity.AddDomainEvent(DomainEvent.Create((eventId, ts) =>
                new ContractActivatedDomainEvent(
                    ContractId: entity.Id,
                    ContractRefId: entity.ReferenceId,
                    EmployeeId: entity.EmployeeId,
                    EmploymentId: entity.EmploymentId,
                    ContractNumber: entity.ContractNumber,
                    EventId: eventId,
                    OccurredOnUtc: ts)));
        }

        return entity;
    }

    public bool Update(
        string contractNumber,
        string contractType,
        DateTimeOffset startDate,
        Guid? employmentId = null,
        DateTimeOffset? endDate = null,
        DateTimeOffset? signedDate = null,
        int? probationDays = null,
        int? noticePeriodDays = null,
        decimal? baseSalary = null,
        string? currency = null,
        string? payFrequency = null,
        string? workSchedule = null,
        string? workLocation = null,
        string? documentFileRefId = null,
        string? notes = null)
    {
        EnsureNotDeleted();

        if (Status == ContractStatus.Terminated.Key || Status == ContractStatus.Renewed.Key)
        {
            throw new InvalidOperationException($"Cannot modify a contract in '{Status}' status.");
        }

        if (probationDays.HasValue && probationDays.Value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(probationDays), "ProbationDays cannot be negative.");
        }

        if (noticePeriodDays.HasValue && noticePeriodDays.Value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(noticePeriodDays), "NoticePeriodDays cannot be negative.");
        }

        var resolvedType = global::Villsource.FSH.Modules.Employees.Contracts.Constants.ContractType.FromKey(contractType);
        var resolvedPayFreq = string.IsNullOrWhiteSpace(payFrequency)
            ? global::Villsource.FSH.Modules.Employees.Contracts.Constants.PayFrequency.Monthly
            : global::Villsource.FSH.Modules.Employees.Contracts.Constants.PayFrequency.FromKey(payFrequency);

        var normalizedNumber = ContractRules.NormalizeAndValidateContractNumber(contractNumber);
        var (utcStart, utcEnd) = ContractRules.NormalizeAndValidateDates(resolvedType, startDate, endDate);
        var normalizedCurrency = ContractRules.NormalizeAndValidateCurrency(baseSalary, currency);
        var utcSigned = signedDate?.ToUniversalTime();
        var normSchedule = EmployeeRules.NormalizeOptional(workSchedule);
        var normLocation = EmployeeRules.NormalizeOptional(workLocation);
        var normDoc = EmployeeRules.NormalizeOptional(documentFileRefId);
        var normNotes = EmployeeRules.NormalizeOptional(notes);

        if (string.Equals(ContractNumber, normalizedNumber, StringComparison.Ordinal) &&
            string.Equals(ContractType, resolvedType.Key, StringComparison.Ordinal) &&
            EmploymentId == employmentId &&
            StartDate == utcStart &&
            EndDate == utcEnd &&
            SignedDate == utcSigned &&
            ProbationDays == probationDays &&
            NoticePeriodDays == noticePeriodDays &&
            BaseSalary == baseSalary &&
            string.Equals(Currency, normalizedCurrency, StringComparison.Ordinal) &&
            string.Equals(PayFrequency, resolvedPayFreq.Key, StringComparison.Ordinal) &&
            string.Equals(WorkSchedule, normSchedule, StringComparison.Ordinal) &&
            string.Equals(WorkLocation, normLocation, StringComparison.Ordinal) &&
            string.Equals(DocumentFileRefId, normDoc, StringComparison.Ordinal) &&
            string.Equals(Notes, normNotes, StringComparison.Ordinal))
        {
            return false;
        }

        ContractNumber = normalizedNumber;
        ContractType = resolvedType.Key;
        EmploymentId = employmentId;
        StartDate = utcStart;
        EndDate = utcEnd;
        SignedDate = utcSigned;
        ProbationDays = probationDays;
        NoticePeriodDays = noticePeriodDays;
        BaseSalary = baseSalary;
        Currency = normalizedCurrency;
        PayFrequency = resolvedPayFreq.Key;
        WorkSchedule = normSchedule;
        WorkLocation = normLocation;
        DocumentFileRefId = normDoc;
        Notes = normNotes;

        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new ContractUpdatedDomainEvent(
                ContractId: Id,
                ContractRefId: ReferenceId,
                EmployeeId: EmployeeId,
                EmploymentId: EmploymentId,
                ContractNumber: ContractNumber,
                EventId: eventId,
                OccurredOnUtc: ts)));

        return true;
    }

    public void MapEmployment(Guid? employmentId)
    {
        EnsureNotDeleted();
        if (EmploymentId == employmentId)
        {
            return;
        }

        EmploymentId = employmentId;
        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new ContractUpdatedDomainEvent(
                ContractId: Id,
                ContractRefId: ReferenceId,
                EmployeeId: EmployeeId,
                EmploymentId: EmploymentId,
                ContractNumber: ContractNumber,
                EventId: eventId,
                OccurredOnUtc: ts)));
    }

    public void Activate(DateTimeOffset? signedDate = null)
    {
        EnsureNotDeleted();
        if (Status == ContractStatus.Terminated.Key || Status == ContractStatus.Renewed.Key)
        {
            throw new InvalidOperationException($"Cannot activate a contract in '{Status}' status.");
        }

        if (signedDate.HasValue)
        {
            SignedDate = signedDate.Value.ToUniversalTime();
        }

        if (IsActive && Status == ContractStatus.Active.Key)
        {
            return;
        }

        Status = ContractStatus.Active.Key;
        IsActive = true;

        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new ContractActivatedDomainEvent(
                ContractId: Id,
                ContractRefId: ReferenceId,
                EmployeeId: EmployeeId,
                EmploymentId: EmploymentId,
                ContractNumber: ContractNumber,
                EventId: eventId,
                OccurredOnUtc: ts)));
    }

    public void MarkRenewed()
    {
        EnsureNotDeleted();
        if (Status == ContractStatus.Terminated.Key)
        {
            throw new InvalidOperationException("Cannot renew a terminated contract.");
        }

        Status = ContractStatus.Renewed.Key;
        IsActive = false;
    }

    public void Terminate(DateTimeOffset terminationDate, string? reason = null)
    {
        EnsureNotDeleted();
        if (Status == ContractStatus.Terminated.Key)
        {
            return;
        }

        var utcTerm = terminationDate.ToUniversalTime();
        if (utcTerm < StartDate)
        {
            utcTerm = StartDate;
        }

        Status = ContractStatus.Terminated.Key;
        TerminationDate = utcTerm;
        TerminationReason = EmployeeRules.NormalizeOptional(reason);
        IsActive = false;

        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new ContractTerminatedDomainEvent(
                ContractId: Id,
                ContractRefId: ReferenceId,
                EmployeeId: EmployeeId,
                EmploymentId: EmploymentId,
                ContractNumber: ContractNumber,
                TerminationDate: utcTerm,
                Reason: TerminationReason,
                EventId: eventId,
                OccurredOnUtc: ts)));
    }

    public void Delete(string? deletedBy = null)
    {
        if (IsDeleted) return;

        DeletedOnUtc = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
        IsDeleted = true;
        IsActive = false;

        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new ContractDeletedDomainEvent(
                ContractId: Id,
                ContractRefId: ReferenceId,
                EmployeeId: EmployeeId,
                ContractNumber: ContractNumber,
                EventId: eventId,
                OccurredOnUtc: ts)));
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"Employment contract '{ReferenceId}' has already been deleted.");
        }
    }
}
