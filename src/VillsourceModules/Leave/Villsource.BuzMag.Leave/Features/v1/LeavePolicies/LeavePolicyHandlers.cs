using System.Net;
using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.LeavePolicies;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.LeavePolicies;

namespace Villsource.BuzMag.Leave.Features.v1.LeavePolicies;

public sealed class CreateLeavePolicyCommandValidator : AbstractValidator<CreateLeavePolicyCommand>
{
    public CreateLeavePolicyCommandValidator()
    {
        RuleFor(x => x.LeaveTypeRefId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(LeaveRules.MaxCodeLength);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(LeaveRules.MaxNameLength);
        RuleFor(x => x.AccrualType)
            .Must(AccrualType.IsValidKey)
            .WithMessage($"AccrualType must be one of: {AccrualType.AllowedKeysDescription}.");
        RuleFor(x => x.MaxCarryOverDays).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.CarryOverExpiryMonths).GreaterThan(0).When(x => x.CarryOverExpiryMonths.HasValue);
    }
}

public sealed class CreateLeavePolicyCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<CreateLeavePolicyCommand, string>
{
    public async ValueTask<string> Handle(CreateLeavePolicyCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string normalizedCode = LeaveRules.NormalizeCode(command.Code, nameof(command.Code));
        bool exists = await dbContext.LeavePolicies
            .AnyAsync(x => x.Code == normalizedCode, cancellationToken)
            .ConfigureAwait(false);

        if (exists)
        {
            throw new CustomException($"Leave policy with code '{normalizedCode}' already exists.", [], HttpStatusCode.Conflict);
        }

        Guid leaveTypeId = await dbContext.LeaveTypes
            .Where(x => x.ReferenceId == command.LeaveTypeRefId)
            .Select(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (leaveTypeId == Guid.Empty)
        {
            throw new NotFoundException($"Leave type '{command.LeaveTypeRefId}' was not found.");
        }

        var entity = LeavePolicy.Create(
            leaveTypeId,
            command.Code,
            command.Name,
            AccrualType.FromKey(command.AccrualType),
            command.MaxCarryOverDays,
            command.CarryOverExpiryMonths,
            command.BlockOnUnscheduledDay);

        if (command.EntitlementRules is { Count: > 0 })
        {
            entity.ReplaceEntitlementRules(
                command.EntitlementRules.Select(r => (r.MinTenureMonths, r.MaxTenureMonths, r.EntitlementUnits)));
        }

        await dbContext.LeavePolicies.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.ReferenceId;
    }
}

public sealed class UpdateLeavePolicyCommandValidator : AbstractValidator<UpdateLeavePolicyCommand>
{
    public UpdateLeavePolicyCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(LeaveRules.MaxNameLength);
        RuleFor(x => x.AccrualType)
            .Must(AccrualType.IsValidKey)
            .WithMessage($"AccrualType must be one of: {AccrualType.AllowedKeysDescription}.");
        RuleFor(x => x.MaxCarryOverDays).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.CarryOverExpiryMonths).GreaterThan(0).When(x => x.CarryOverExpiryMonths.HasValue);
    }
}

public sealed class UpdateLeavePolicyCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<UpdateLeavePolicyCommand, Unit>
{
    public async ValueTask<Unit> Handle(UpdateLeavePolicyCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var entity = await dbContext.LeavePolicies
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave policy '{refId}' was not found.");

        entity.Update(
            command.Name,
            AccrualType.FromKey(command.AccrualType),
            command.MaxCarryOverDays,
            command.CarryOverExpiryMonths,
            command.BlockOnUnscheduledDay);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class ReplaceEntitlementRulesCommandValidator : AbstractValidator<ReplaceEntitlementRulesCommand>
{
    public ReplaceEntitlementRulesCommandValidator()
    {
        RuleFor(x => x.PolicyRefId).NotEmpty();
        RuleFor(x => x.Rules).NotNull();
        RuleForEach(x => x.Rules).ChildRules(rule =>
        {
            rule.RuleFor(r => r.MinTenureMonths).GreaterThanOrEqualTo(0);
            rule.RuleFor(r => r.MaxTenureMonths)
                .GreaterThanOrEqualTo(r => r.MinTenureMonths)
                .When(r => r.MaxTenureMonths.HasValue);
            rule.RuleFor(r => r.EntitlementUnits).GreaterThanOrEqualTo(0m);
        });
    }
}

public sealed class ReplaceEntitlementRulesCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<ReplaceEntitlementRulesCommand, Unit>
{
    public async ValueTask<Unit> Handle(ReplaceEntitlementRulesCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var entity = await dbContext.LeavePolicies
            .Include(x => x.EntitlementRules)
            .FirstOrDefaultAsync(x => x.ReferenceId == command.PolicyRefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave policy '{command.PolicyRefId}' was not found.");

        entity.ReplaceEntitlementRules(
            command.Rules.Select(r => (r.MinTenureMonths, r.MaxTenureMonths, r.EntitlementUnits)));

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class ActivateLeavePolicyCommandValidator : AbstractValidator<ActivateLeavePolicyCommand>
{
    public ActivateLeavePolicyCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class ActivateLeavePolicyCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<ActivateLeavePolicyCommand, Unit>
{
    public async ValueTask<Unit> Handle(ActivateLeavePolicyCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var entity = await dbContext.LeavePolicies
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave policy '{refId}' was not found.");

        entity.Activate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class DeactivateLeavePolicyCommandValidator : AbstractValidator<DeactivateLeavePolicyCommand>
{
    public DeactivateLeavePolicyCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeactivateLeavePolicyCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<DeactivateLeavePolicyCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeactivateLeavePolicyCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var entity = await dbContext.LeavePolicies
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave policy '{refId}' was not found.");

        entity.Deactivate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class DeleteLeavePolicyCommandValidator : AbstractValidator<DeleteLeavePolicyCommand>
{
    public DeleteLeavePolicyCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeleteLeavePolicyCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<DeleteLeavePolicyCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeleteLeavePolicyCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var entity = await dbContext.LeavePolicies
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave policy '{refId}' was not found.");

        entity.Delete(null);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class GetLeavePolicyByRefIdQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<GetLeavePolicyByRefIdQuery, LeavePolicyDto>
{
    public async ValueTask<LeavePolicyDto> Handle(GetLeavePolicyByRefIdQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string refId = query.RefId.Trim();
        var entity = await dbContext.LeavePolicies
            .AsNoTracking()
            .Include(x => x.EntitlementRules)
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave policy '{refId}' was not found.");

        string leaveTypeRefId = await dbContext.LeaveTypes
            .AsNoTracking()
            .Where(x => x.Id == entity.LeaveTypeId)
            .Select(x => x.ReferenceId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false) ?? string.Empty;

        return new LeavePolicyDto(
            entity.ReferenceId,
            leaveTypeRefId,
            entity.Code,
            entity.Name,
            entity.AccrualType.Key,
            entity.MaxCarryOverDays,
            entity.CarryOverExpiryMonths,
            entity.BlockOnUnscheduledDay,
            entity.IsActive,
            entity.EntitlementRules
                .OrderBy(r => r.MinTenureMonths)
                .Select(r => new LeaveEntitlementRuleDto(r.MinTenureMonths, r.MaxTenureMonths, r.EntitlementUnits))
                .ToList());
    }
}

public sealed class SearchLeavePoliciesQueryValidator : AbstractValidator<SearchLeavePoliciesQuery>
{
    public SearchLeavePoliciesQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

public sealed class SearchLeavePoliciesQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<SearchLeavePoliciesQuery, PagedResponse<LeavePolicyDto>>
{
    public async ValueTask<PagedResponse<LeavePolicyDto>> Handle(
        SearchLeavePoliciesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        IQueryable<LeavePolicy> q = dbContext.LeavePolicies
            .AsNoTracking()
            .Include(x => x.EntitlementRules);

        if (!string.IsNullOrWhiteSpace(query.LeaveTypeRefId))
        {
            Guid? leaveTypeId = await dbContext.LeaveTypes
                .AsNoTracking()
                .Where(x => x.ReferenceId == query.LeaveTypeRefId)
                .Select(x => (Guid?)x.Id)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (!leaveTypeId.HasValue)
            {
                return new PagedResponse<LeavePolicyDto>
                {
                    Items = [],
                    PageNumber = query.PageNumber,
                    PageSize = query.PageSize,
                    TotalCount = 0,
                    TotalPages = 0
                };
            }

            q = q.Where(x => x.LeaveTypeId == leaveTypeId.Value);
        }

        if (query.IsActive.HasValue)
        {
            q = q.Where(x => x.IsActive == query.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string kw = query.Keyword.Trim();
            if (dbContext.Database.IsNpgsql())
            {
                string pattern = $"%{kw}%";
                q = q.Where(x => EF.Functions.ILike(x.Code, pattern) || EF.Functions.ILike(x.Name, pattern));
            }
            else
            {
                q = q.Where(x => x.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.Name.Contains(kw, StringComparison.OrdinalIgnoreCase));
            }
        }

        var page = await PagedResponseHelper.CreateAsync(q.OrderBy(x => x.Code), query.PageNumber, query.PageSize, cancellationToken).ConfigureAwait(false);

        var typeIds = page.Items.Select(x => x.LeaveTypeId).Distinct().ToList();
        var typeRefMap = await dbContext.LeaveTypes
            .AsNoTracking()
            .Where(x => typeIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.ReferenceId, cancellationToken)
            .ConfigureAwait(false);

        return new PagedResponse<LeavePolicyDto>
        {
            Items = page.Items.Select(entity => new LeavePolicyDto(
                entity.ReferenceId,
                typeRefMap.GetValueOrDefault(entity.LeaveTypeId, string.Empty),
                entity.Code,
                entity.Name,
                entity.AccrualType.Key,
                entity.MaxCarryOverDays,
                entity.CarryOverExpiryMonths,
                entity.BlockOnUnscheduledDay,
                entity.IsActive,
                entity.EntitlementRules
                    .OrderBy(r => r.MinTenureMonths)
                    .Select(r => new LeaveEntitlementRuleDto(r.MinTenureMonths, r.MaxTenureMonths, r.EntitlementUnits))
                    .ToList())).ToList(),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount,
            TotalPages = page.TotalPages
        };
    }
}
