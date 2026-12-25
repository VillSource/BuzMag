using Riok.Mapperly.Abstractions;
using Villsource.BuzMag.Organization.Contracts.Services.Dtos;
using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.Services.Dtos;
using Villsource.BuzMag.People.Domain.Persons;
using Villsource.BuzMag.People.Domain.PositionAssignments;
using Villsource.BuzMag.People.Domain.WorkRelationships;

namespace Villsource.BuzMag.People.Services.Directory;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class PeopleDirectoryMapper
{
    [MapProperty(nameof(PositionAssignment.ReferenceId), nameof(WorkerSeatSummaryDto.PositionAssignmentRefId))]
    internal static partial WorkerSeatSummaryDto ToSeatSummaryDto(this PositionAssignment seat);

    [MapProperty(nameof(PositionAssignment.ReferenceId), nameof(PositionIncumbentWorkerDto.PositionAssignmentRefId))]
    internal static partial PositionIncumbentWorkerDto ToIncumbentWorkerDto(
        this PositionAssignment assignment,
        WorkerDirectoryDto worker);

    internal static WorkerRelationshipSummaryDto ToRelationshipSummaryDto(
        this WorkRelationship wr,
        string statusAsOf,
        PositionAssignment? primarySeat) =>
        new(
            WorkRelationshipRefId: wr.ReferenceId,
            LegalEntityRefId: wr.LegalEntityRefId,
            WorkerCode: wr.WorkerCode,
            WorkerType: wr.WorkerType,
            EngagementCategory: wr.EngagementCategory,
            Status: statusAsOf,
            IsPrimaryRelationship: wr.IsPrimaryRelationship,
            HireDate: wr.HireDate,
            PrimarySeat: primarySeat?.ToSeatSummaryDto());

    internal static WorkerDirectoryDto ToWorkerDirectoryDto(
        this WorkRelationship wr,
        Person person,
        DateTimeOffset utc)
    {
        var nameSlice = person.GetNameSliceAsOf(utc);
        var fullName = nameSlice?.FullName ?? person.FullName;
        var intlName = nameSlice?.InternationalFullName ?? person.InternationalFullName;
        var statusAsOf = wr.GetStatusAsOf(utc);
        var primarySeat = wr.GetPrimaryPositionAsOf(utc);

        return new WorkerDirectoryDto(
            WorkRelationshipRefId: wr.ReferenceId,
            PersonRefId: person.ReferenceId,
            UserId: person.UserId,
            LegalEntityRefId: wr.LegalEntityRefId,
            WorkerCode: wr.WorkerCode,
            WorkerType: wr.WorkerType,
            EngagementCategory: wr.EngagementCategory,
            Status: statusAsOf,
            FullName: fullName,
            InternationalFullName: intlName,
            PrimaryWorkEmail: person.PrimaryWorkEmail,
            WorkPhone: person.WorkPhone,
            IsActive: person.IsActive && WorkRelationshipStatus.FromKey(statusAsOf).IsOperational,
            PrimarySeat: primarySeat?.ToSeatSummaryDto());
    }

    internal static WorkerScheduleContextDto ToWorkerScheduleContextDto(
        this WorkRelationship wr,
        Person person,
        DateTimeOffset utc)
    {
        var nameSlice = person.GetNameSliceAsOf(utc);
        var fullName = nameSlice?.FullName ?? person.FullName;
        var intlName = nameSlice?.InternationalFullName ?? person.InternationalFullName;
        var statusAsOf = wr.GetStatusAsOf(utc);
        var primarySeat = wr.GetPrimaryPositionAsOf(utc);

        return new WorkerScheduleContextDto(
            WorkRelationshipRefId: wr.ReferenceId,
            PersonRefId: person.ReferenceId,
            UserId: person.UserId,
            WorkerCode: wr.WorkerCode,
            FullName: fullName,
            InternationalFullName: intlName,
            LegalEntityRefId: wr.LegalEntityRefId,
            WorkLocationTaxBranchRefId: primarySeat?.WorkLocationTaxBranchRefId,
            OrgUnitRefId: primarySeat?.OrgUnitRefId,
            PositionRefId: primarySeat?.PositionRefId,
            HireDate: wr.HireDate,
            IsActive: person.IsActive && WorkRelationshipStatus.FromKey(statusAsOf).IsOperational);
    }

    internal static PersonDirectoryDto ToPersonDirectoryDto(
        this Person person,
        DateTimeOffset utc,
        IReadOnlyList<WorkerRelationshipSummaryDto> activeRelSummaries,
        WorkerSeatSummaryDto? primarySeatOverall)
    {
        var nameSlice = person.GetNameSliceAsOf(utc);
        var title = nameSlice?.Title ?? person.Title;
        var first = nameSlice?.FirstName ?? person.FirstName;
        var middle = nameSlice is not null ? nameSlice.MiddleName : person.MiddleName;
        var last = nameSlice?.LastName ?? person.LastName;
        var intlTitle = nameSlice?.InternationalTitle ?? person.InternationalTitle;
        var intlFirst = nameSlice?.InternationalFirstName ?? person.InternationalFirstName;
        var intlMiddle = nameSlice is not null ? nameSlice.InternationalMiddleName : person.InternationalMiddleName;
        var intlLast = nameSlice?.InternationalLastName ?? person.InternationalLastName;

        return new PersonDirectoryDto(
            PersonRefId: person.ReferenceId,
            UserId: person.UserId,
            Title: title,
            FirstName: first,
            MiddleName: middle,
            LastName: last,
            FullName: PersonRules.FormatFullName(title, first, middle, last),
            InternationalTitle: intlTitle,
            InternationalFirstName: intlFirst,
            InternationalMiddleName: intlMiddle,
            InternationalLastName: intlLast,
            InternationalFullName: PersonRules.FormatFullName(intlTitle, intlFirst, intlMiddle, intlLast),
            Nickname: person.Nickname,
            PrimaryWorkEmail: person.PrimaryWorkEmail,
            WorkPhone: person.WorkPhone,
            MobilePhone: person.MobilePhone,
            AvatarFileRefId: person.AvatarFileRefId,
            IsActive: person.IsActive,
            PrimarySeat: primarySeatOverall,
            ActiveWorkRelationships: activeRelSummaries);
    }

    internal static ResolvedHumanApproverDto ToHumanApproverDto(
        string requesterPositionRefId,
        EffectiveManagerResolutionDto seatResolution,
        IReadOnlyList<PositionIncumbentWorkerDto> incumbents)
    {
        var workers = incumbents.Select(i => i.Worker).ToList();
        var primary = incumbents
            .OrderByDescending(i => i.IsPrimary)
            .ThenBy(i => i.EffectiveFrom)
            .Select(i => i.Worker)
            .FirstOrDefault();

        return new ResolvedHumanApproverDto(
            RequesterPositionRefId: requesterPositionRefId,
            NominalManagerPosition: seatResolution.NominalManagerPosition,
            EffectiveApproverPosition: seatResolution.EffectiveApproverPosition,
            ResolutionSource: seatResolution.ResolutionSource,
            IsDelegated: seatResolution.IsDelegated,
            AppliedDelegation: seatResolution.ActiveDelegation,
            EffectiveApproverWorkers: workers,
            PrimaryApproverWorker: primary);
    }
}
