using System.Diagnostics.CodeAnalysis;
using Riok.Mapperly.Abstractions;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Mappers;

internal sealed record WorkRelationshipSnapshot(
    string ReferenceId,
    string LegalEntityRefId,
    string WorkerCode,
    string WorkerType,
    string EngagementCategory,
    string? AgencyVendorRefId,
    string CurrentStatus,
    DateTimeOffset OriginalHireDate,
    DateTimeOffset HireDate,
    DateTimeOffset? ProbationEndDate,
    DateTimeOffset? ExpectedEndDate,
    DateTimeOffset? TerminationDate,
    string? TerminationCategory,
    bool IsPrimaryRelationship,
    bool IsActive);

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class WorkRelationshipMapper
{
    internal static partial WorkRelationshipSnapshot ToSnapshot(this WorkRelationship wr);

    internal static partial WorkRelationshipPeriodDto ToPeriodDto(this WorkRelationshipPeriod period);

    [MapProperty([nameof(WorkRelationship.Person), nameof(Person.ReferenceId)], nameof(WorkRelationshipDetailDto.PersonRefId))]
    [MapProperty([nameof(WorkRelationship.Person), nameof(Person.UserId)], nameof(WorkRelationshipDetailDto.UserId))]
    [MapProperty([nameof(WorkRelationship.Person), nameof(Person.FullName)], nameof(WorkRelationshipDetailDto.FullName))]
    [MapProperty([nameof(WorkRelationship.Person), nameof(Person.InternationalFullName)], nameof(WorkRelationshipDetailDto.InternationalFullName))]
    [MapProperty([nameof(WorkRelationship.Person), nameof(Person.PrimaryWorkEmail)], nameof(WorkRelationshipDetailDto.PrimaryWorkEmail))]
    [MapValue(nameof(WorkRelationshipDetailDto.StatusAsOf), "")]
    [MapPropertyFromSource(nameof(WorkRelationshipDetailDto.EvaluatedAsOfUtc), Use = nameof(GetDefaultEvaluatedAsOfUtc))]
    [MapPropertyFromSource(nameof(WorkRelationshipDetailDto.StatusPeriods), Use = nameof(MapPeriods))]
    [MapPropertyFromSource(nameof(WorkRelationshipDetailDto.CreatedOnUtc), Use = nameof(GetCreatedOnUtc))]
    [MapPropertyFromSource(nameof(WorkRelationshipDetailDto.LastModifiedOnUtc), Use = nameof(GetLastModifiedOnUtc))]
    private static partial WorkRelationshipDetailDto ToBaseDetailDto(this WorkRelationship wr);

    internal static WorkRelationshipDetailDto ToDetailDto(this WorkRelationship wr, Person person, DateTimeOffset evaluatedUtc)
    {
        ArgumentNullException.ThrowIfNull(wr);
        ArgumentNullException.ThrowIfNull(person);

        var nameSlice = person.GetNameSliceAsOf(evaluatedUtc);
        return wr.ToBaseDetailDto() with
        {
            PersonRefId = person.ReferenceId,
            UserId = person.UserId,
            FullName = nameSlice?.FullName ?? person.FullName,
            InternationalFullName = nameSlice?.InternationalFullName ?? person.InternationalFullName,
            PrimaryWorkEmail = person.PrimaryWorkEmail,
            StatusAsOf = wr.GetStatusAsOf(evaluatedUtc),
            EvaluatedAsOfUtc = evaluatedUtc
        };
    }

    internal static WorkRelationshipSummaryDto ToSummaryDto(
        this WorkRelationship wr,
        Person person,
        string fullName,
        string internationalFullName,
        DateTimeOffset evaluatedUtc)
    {
        ArgumentNullException.ThrowIfNull(wr);
        ArgumentNullException.ThrowIfNull(person);

        var primarySeat = wr.GetPrimaryPositionAsOf(evaluatedUtc);
        return new WorkRelationshipSummaryDto(
            ReferenceId: wr.ReferenceId,
            PersonRefId: person.ReferenceId,
            UserId: person.UserId,
            FullName: fullName,
            InternationalFullName: internationalFullName,
            PrimaryWorkEmail: person.PrimaryWorkEmail,
            LegalEntityRefId: wr.LegalEntityRefId,
            WorkerCode: wr.WorkerCode,
            WorkerType: wr.WorkerType,
            EngagementCategory: wr.EngagementCategory,
            StatusAsOf: wr.GetStatusAsOf(evaluatedUtc),
            CurrentStatus: wr.CurrentStatus,
            IsPrimaryRelationship: wr.IsPrimaryRelationship,
            IsActive: wr.IsActive,
            HireDate: wr.HireDate,
            ProbationEndDate: wr.ProbationEndDate,
            ExpectedEndDate: wr.ExpectedEndDate,
            TerminationDate: wr.TerminationDate,
            PrimaryPositionRefId: primarySeat?.PositionRefId,
            PrimaryPositionCode: primarySeat?.PositionCode,
            PrimaryPositionTitle: primarySeat?.PositionTitle,
            PrimaryOrgUnitRefId: primarySeat?.OrgUnitRefId);
    }

    [SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance")]
    private static IReadOnlyList<WorkRelationshipPeriodDto> MapPeriods(WorkRelationship wr) =>
        wr.Periods
            .Where(p => !p.IsDeleted && (!p.EffectiveTo.HasValue || p.EffectiveTo.Value > p.EffectiveFrom))
            .OrderByDescending(p => p.EffectiveFrom)
            .Select(ToPeriodDto)
            .ToList();

    private static DateTimeOffset GetDefaultEvaluatedAsOfUtc(WorkRelationship wr) => wr.CreatedOnUtc;
    private static DateTimeOffset GetCreatedOnUtc(WorkRelationship wr) => wr.CreatedOnUtc;
    private static DateTimeOffset? GetLastModifiedOnUtc(WorkRelationship wr) => wr.LastModifiedOnUtc;
}
