using System.Net;
using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.Requests;

namespace Villsource.BuzMag.Leave.Features.v1.Requests;

public sealed class CreateLeaveRequestDraftCommandValidator : AbstractValidator<CreateLeaveRequestDraftCommand>
{
    public CreateLeaveRequestDraftCommandValidator()
    {
        RuleFor(x => x.EmployeeRefId).NotEmpty().MaximumLength(LeaveRules.MaxRefIdLength);
        RuleFor(x => x.LeaveTypeRefId).NotEmpty();
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate);
        RuleFor(x => x.Portion)
            .Must(LeaveDayPortion.IsValidKey)
            .WithMessage($"Portion must be one of: {LeaveDayPortion.AllowedKeysDescription}.");
        RuleFor(x => x.RequestedHoursPerDay)
            .GreaterThan(0m)
            .When(x => string.Equals(x.Portion, LeaveDayPortion.Hours.Key, StringComparison.OrdinalIgnoreCase));
        RuleFor(x => x.Reason).MaximumLength(LeaveRules.MaxReasonLength);
    }
}

public sealed class CreateLeaveRequestDraftCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<CreateLeaveRequestDraftCommand, string>
{
    public async ValueTask<string> Handle(CreateLeaveRequestDraftCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string leaveTypeRefId = command.LeaveTypeRefId.Trim();
        var leaveType = await dbContext.LeaveTypes
            .AsNoTracking()
            .Where(x => x.ReferenceId == leaveTypeRefId)
            .Select(x => new { x.Id, x.Code, x.IsActive })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave type '{leaveTypeRefId}' was not found.");

        if (!leaveType.IsActive)
        {
            throw new CustomException($"Leave type '{leaveType.Code}' is inactive.", [], HttpStatusCode.UnprocessableEntity);
        }

        var portion = LeaveDayPortion.FromKey(command.Portion);
        var unitType = ResolveUnitType(portion);
        string requestNo = $"LV-{command.StartDate:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var entity = LeaveRequest.CreateDraft(
            requestNo,
            command.EmployeeRefId,
            leaveType.Id,
            command.StartDate,
            command.EndDate,
            portion,
            command.RequestedHoursPerDay,
            unitType,
            command.Reason,
            command.AttachmentRefs);

        await dbContext.LeaveRequests.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.ReferenceId;
    }

    internal static LeaveUnitType ResolveUnitType(LeaveDayPortion portion)
    {
        if (portion == LeaveDayPortion.Hours)
        {
            return LeaveUnitType.Hour;
        }

        if (portion == LeaveDayPortion.FirstHalf || portion == LeaveDayPortion.SecondHalf)
        {
            return LeaveUnitType.HalfDay;
        }

        return LeaveUnitType.FullDay;
    }
}

public sealed class UpdateLeaveRequestDraftCommandValidator : AbstractValidator<UpdateLeaveRequestDraftCommand>
{
    public UpdateLeaveRequestDraftCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty();
        RuleFor(x => x.LeaveTypeRefId).NotEmpty();
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate);
        RuleFor(x => x.Portion)
            .Must(LeaveDayPortion.IsValidKey)
            .WithMessage($"Portion must be one of: {LeaveDayPortion.AllowedKeysDescription}.");
        RuleFor(x => x.RequestedHoursPerDay)
            .GreaterThan(0m)
            .When(x => string.Equals(x.Portion, LeaveDayPortion.Hours.Key, StringComparison.OrdinalIgnoreCase));
        RuleFor(x => x.Reason).MaximumLength(LeaveRules.MaxReasonLength);
    }
}

public sealed class UpdateLeaveRequestDraftCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<UpdateLeaveRequestDraftCommand, Unit>
{
    public async ValueTask<Unit> Handle(UpdateLeaveRequestDraftCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string requestRefId = command.RefId.Trim();
        var entity = await dbContext.LeaveRequests
            .Include(x => x.Days)
            .FirstOrDefaultAsync(x => x.ReferenceId == requestRefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave request '{requestRefId}' was not found.");

        if (entity.Status != LeaveRequestStatus.Draft && entity.Status != LeaveRequestStatus.Returned)
        {
            throw new CustomException(
                $"Only DRAFT or RETURNED leave requests can be updated. Current status: {entity.Status.Key}.",
                [],
                HttpStatusCode.Conflict);
        }

        string leaveTypeRefId = command.LeaveTypeRefId.Trim();
        var leaveType = await dbContext.LeaveTypes
            .AsNoTracking()
            .Where(x => x.ReferenceId == leaveTypeRefId)
            .Select(x => new { x.Id, x.Code, x.IsActive })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave type '{leaveTypeRefId}' was not found.");

        if (!leaveType.IsActive)
        {
            throw new CustomException($"Leave type '{leaveType.Code}' is inactive.", [], HttpStatusCode.UnprocessableEntity);
        }

        var portion = LeaveDayPortion.FromKey(command.Portion);
        var unitType = CreateLeaveRequestDraftCommandHandler.ResolveUnitType(portion);

        if (entity.Days.Count > 0)
        {
            dbContext.LeaveRequestDays.RemoveRange(entity.Days.ToList());
            entity.ClearCalculatedSnapshot();
        }

        entity.UpdateDraft(
            leaveType.Id,
            command.StartDate,
            command.EndDate,
            portion,
            command.RequestedHoursPerDay,
            unitType,
            command.Reason,
            command.AttachmentRefs);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class GetLeaveRequestByRefIdQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<GetLeaveRequestByRefIdQuery, LeaveRequestDto>
{
    public async ValueTask<LeaveRequestDto> Handle(GetLeaveRequestByRefIdQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string requestRefId = query.RefId.Trim();
        var entity = await dbContext.LeaveRequests
            .AsNoTracking()
            .Include(x => x.Days)
            .FirstOrDefaultAsync(x => x.ReferenceId == requestRefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave request '{requestRefId}' was not found.");

        string leaveTypeRefId = await dbContext.LeaveTypes
            .AsNoTracking()
            .Where(x => x.Id == entity.LeaveTypeId)
            .Select(x => x.ReferenceId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false) ?? string.Empty;

        return ToDto(entity, leaveTypeRefId);
    }

    internal static LeaveRequestDto ToDto(LeaveRequest entity, string leaveTypeRefId) => new(
        entity.ReferenceId,
        entity.RequestNo,
        entity.EmployeeRefId,
        leaveTypeRefId,
        entity.PolicyYear,
        entity.StartDate,
        entity.EndDate,
        entity.Portion.Key,
        entity.RequestedHoursPerDay,
        entity.TotalUnits,
        entity.UnitType.Key,
        entity.Reason,
        entity.AttachmentRefs,
        entity.Status.Key,
        entity.SubmittedAt,
        entity.CurrentWorkflowInstanceId,
        entity.ExternalWorkflowStatus,
        entity.Days
            .OrderBy(d => d.LeaveDate)
            .Select(d => new LeaveRequestDayDto(
                d.LeaveDate,
                d.Portion.Key,
                d.DeductedUnits,
                d.ResolvedDayType,
                d.ShiftDefinitionRefId,
                d.WasCounted))
            .ToList());
}

public sealed class SearchLeaveRequestsQueryValidator : AbstractValidator<SearchLeaveRequestsQuery>
{
    public SearchLeaveRequestsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.Status)
            .Must(LeaveRequestStatus.IsValidKey)
            .When(x => !string.IsNullOrWhiteSpace(x.Status))
            .WithMessage($"Status must be one of: {LeaveRequestStatus.AllowedKeysDescription}.");
    }
}

public sealed class SearchLeaveRequestsQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<SearchLeaveRequestsQuery, PagedResponse<LeaveRequestDto>>
{
    public async ValueTask<PagedResponse<LeaveRequestDto>> Handle(
        SearchLeaveRequestsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        IQueryable<LeaveRequest> q = dbContext.LeaveRequests
            .AsNoTracking()
            .Include(x => x.Days);

        if (!string.IsNullOrWhiteSpace(query.EmployeeRefId))
        {
            string employeeRefId = query.EmployeeRefId.Trim();
            q = q.Where(x => x.EmployeeRefId == employeeRefId);
        }

        if (!string.IsNullOrWhiteSpace(query.LeaveTypeRefId))
        {
            string leaveTypeRefId = query.LeaveTypeRefId.Trim();
            Guid? leaveTypeId = await dbContext.LeaveTypes
                .AsNoTracking()
                .Where(x => x.ReferenceId == leaveTypeRefId)
                .Select(x => (Guid?)x.Id)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (!leaveTypeId.HasValue)
            {
                return EmptyPage(query.PageNumber, query.PageSize);
            }

            q = q.Where(x => x.LeaveTypeId == leaveTypeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = LeaveRequestStatus.FromKey(query.Status);
            q = q.Where(x => x.Status == status);
        }

        if (query.PolicyYear.HasValue)
        {
            q = q.Where(x => x.PolicyYear == query.PolicyYear.Value);
        }

        if (query.FromDate.HasValue)
        {
            q = q.Where(x => x.EndDate >= query.FromDate.Value);
        }

        if (query.ToDate.HasValue)
        {
            q = q.Where(x => x.StartDate <= query.ToDate.Value);
        }

        var page = await PagedResponseHelper.CreateAsync(
            q.OrderByDescending(x => x.StartDate).ThenByDescending(x => x.RequestNo),
            query.PageNumber,
            query.PageSize,
            cancellationToken).ConfigureAwait(false);

        var typeIds = page.Items.Select(x => x.LeaveTypeId).Distinct().ToList();
        var typeRefMap = typeIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await dbContext.LeaveTypes
                .AsNoTracking()
                .Where(x => typeIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.ReferenceId, cancellationToken)
                .ConfigureAwait(false);

        return new PagedResponse<LeaveRequestDto>
        {
            Items = page.Items.Select(entity => GetLeaveRequestByRefIdQueryHandler.ToDto(
                entity,
                typeRefMap.GetValueOrDefault(entity.LeaveTypeId, string.Empty))).ToList(),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount,
            TotalPages = page.TotalPages
        };
    }

    private static PagedResponse<LeaveRequestDto> EmptyPage(int pageNumber, int pageSize) => new()
    {
        Items = [],
        PageNumber = pageNumber,
        PageSize = pageSize,
        TotalCount = 0,
        TotalPages = 0
    };
}
