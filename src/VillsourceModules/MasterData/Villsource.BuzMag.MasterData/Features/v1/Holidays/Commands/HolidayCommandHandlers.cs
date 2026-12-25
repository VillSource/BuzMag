using System.Net;
using Finbuckle.MultiTenant.Abstractions;
using FluentValidation;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Multitenancy;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.Dtos.Holidays;
using Villsource.BuzMag.MasterData.Contracts.v1.Holidays;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.Holidays;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.Holidays.Commands;

public sealed class CreateHolidayCalendarCommandHandler(
    MasterDataDbContext dbContext) : ICommandHandler<CreateHolidayCalendarCommand, string>
{
    public async ValueTask<string> Handle(CreateHolidayCalendarCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string code = command.Code.Trim().ToUpperInvariant();
        if (await dbContext.HolidayCalendars.AnyAsync(c => c.Code == code, cancellationToken).ConfigureAwait(false))
        {
            throw new CustomException($"Holiday calendar '{code}' already exists.", [], HttpStatusCode.Conflict);
        }

        var calendar = HolidayCalendar.Create(
            code,
            command.Name,
            command.InternationalName,
            command.CountryCode,
            command.Description,
            command.IsSystemTemplate,
            command.IsActive);

        await dbContext.HolidayCalendars.AddAsync(calendar, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return calendar.ReferenceId;
    }
}

public sealed class CreateHolidayCalendarCommandValidator : AbstractValidator<CreateHolidayCalendarCommand>
{
    public CreateHolidayCalendarCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(40);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.InternationalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.CountryCode).NotEmpty().Length(2).Matches("^[A-Za-z]{2}$");
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public sealed class UpdateHolidayCalendarCommandHandler(
    MasterDataDbContext dbContext,
    HybridCache? cache = null,
    IMultiTenantContextAccessor<AppTenantInfo>? tenantAccessor = null) : ICommandHandler<UpdateHolidayCalendarCommand, string>
{
    public async ValueTask<string> Handle(UpdateHolidayCalendarCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var calendar = await dbContext.HolidayCalendars
            .FirstOrDefaultAsync(c => c.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Holiday calendar '{refId}' was not found.");

        calendar.Update(command.Name, command.InternationalName, command.CountryCode, command.Description);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await HolidayCacheKeys.InvalidateCalendarAsync(cache, tenantAccessor, calendar.Id, cancellationToken).ConfigureAwait(false);
        return calendar.ReferenceId;
    }
}

public sealed class UpdateHolidayCalendarCommandValidator : AbstractValidator<UpdateHolidayCalendarCommand>
{
    public UpdateHolidayCalendarCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.InternationalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.CountryCode).NotEmpty().Length(2).Matches("^[A-Za-z]{2}$");
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public sealed class ActivateHolidayCalendarCommandHandler(
    MasterDataDbContext dbContext,
    HybridCache? cache = null,
    IMultiTenantContextAccessor<AppTenantInfo>? tenantAccessor = null) : ICommandHandler<ActivateHolidayCalendarCommand, string>
{
    public async ValueTask<string> Handle(ActivateHolidayCalendarCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var calendar = await dbContext.HolidayCalendars
            .FirstOrDefaultAsync(c => c.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Holiday calendar '{refId}' was not found.");

        calendar.Activate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await HolidayCacheKeys.InvalidateCalendarAsync(cache, tenantAccessor, calendar.Id, cancellationToken).ConfigureAwait(false);
        return calendar.ReferenceId;
    }
}

public sealed class ActivateHolidayCalendarCommandValidator : AbstractValidator<ActivateHolidayCalendarCommand>
{
    public ActivateHolidayCalendarCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeactivateHolidayCalendarCommandHandler(
    MasterDataDbContext dbContext,
    HybridCache? cache = null,
    IMultiTenantContextAccessor<AppTenantInfo>? tenantAccessor = null) : ICommandHandler<DeactivateHolidayCalendarCommand, string>
{
    public async ValueTask<string> Handle(DeactivateHolidayCalendarCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var calendar = await dbContext.HolidayCalendars
            .FirstOrDefaultAsync(c => c.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Holiday calendar '{refId}' was not found.");

        calendar.Deactivate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await HolidayCacheKeys.InvalidateCalendarAsync(cache, tenantAccessor, calendar.Id, cancellationToken).ConfigureAwait(false);
        return calendar.ReferenceId;
    }
}

public sealed class DeactivateHolidayCalendarCommandValidator : AbstractValidator<DeactivateHolidayCalendarCommand>
{
    public DeactivateHolidayCalendarCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeleteHolidayCalendarCommandHandler(
    MasterDataDbContext dbContext,
    ICurrentUser? currentUser = null,
    HybridCache? cache = null,
    IMultiTenantContextAccessor<AppTenantInfo>? tenantAccessor = null) : ICommandHandler<DeleteHolidayCalendarCommand, string>
{
    public async ValueTask<string> Handle(DeleteHolidayCalendarCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var calendar = await dbContext.HolidayCalendars
            .FirstOrDefaultAsync(c => c.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Holiday calendar '{refId}' was not found.");

        string? actor = MasterDataQueryHelpers.ResolveActor(currentUser);
        calendar.Delete(actor);

        var childEntries = await dbContext.HolidayEntries
            .Where(e => e.HolidayCalendarId == calendar.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (var childEntry in childEntries)
        {
            childEntry.Delete(actor);
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await HolidayCacheKeys.InvalidateCalendarAsync(cache, tenantAccessor, calendar.Id, cancellationToken).ConfigureAwait(false);
        return calendar.ReferenceId;
    }
}

public sealed class DeleteHolidayCalendarCommandValidator : AbstractValidator<DeleteHolidayCalendarCommand>
{
    public DeleteHolidayCalendarCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class UpsertHolidayEntryCommandHandler(
    MasterDataDbContext dbContext,
    HybridCache? cache = null,
    IMultiTenantContextAccessor<AppTenantInfo>? tenantAccessor = null) : ICommandHandler<UpsertHolidayEntryCommand, string>
{
    public async ValueTask<string> Handle(UpsertHolidayEntryCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string calendarRefId = command.HolidayCalendarRefId.Trim();
        var calendarId = await dbContext.HolidayCalendars
            .AsNoTracking()
            .Where(c => c.ReferenceId == calendarRefId)
            .Select(c => (Guid?)c.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Holiday calendar '{calendarRefId}' was not found.");

        var holidayType = HolidayType.FromKey(command.HolidayType);

        var entry = await dbContext.HolidayEntries
            .FirstOrDefaultAsync(
                e => e.HolidayCalendarId == calendarId && e.HolidayDate == command.HolidayDate,
                cancellationToken)
            .ConfigureAwait(false);

        if (entry is not null)
        {
            entry.Update(
                command.Name,
                command.InternationalName,
                holidayType,
                command.SubstituteForDate,
                command.IsPaidByDefault);
        }
        else
        {
            entry = HolidayEntry.Create(
                calendarId,
                command.HolidayDate,
                command.Name,
                command.InternationalName,
                holidayType,
                command.SubstituteForDate,
                command.IsPaidByDefault);
            await dbContext.HolidayEntries.AddAsync(entry, cancellationToken).ConfigureAwait(false);
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await HolidayCacheKeys.InvalidateCalendarAsync(cache, tenantAccessor, calendarId, cancellationToken).ConfigureAwait(false);
        return entry.ReferenceId;
    }
}

public sealed class UpsertHolidayEntryCommandValidator : AbstractValidator<UpsertHolidayEntryCommand>
{
    public UpsertHolidayEntryCommandValidator()
    {
        RuleFor(x => x.HolidayCalendarRefId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.InternationalName).MaximumLength(200);
        RuleFor(x => x.HolidayType).Must(HolidayType.IsValidKey)
            .WithMessage($"Holiday type must be one of: {HolidayType.AllowedKeysDescription}.");
    }
}

public sealed class RemoveHolidayEntryCommandHandler(
    MasterDataDbContext dbContext,
    ICurrentUser? currentUser = null,
    HybridCache? cache = null,
    IMultiTenantContextAccessor<AppTenantInfo>? tenantAccessor = null) : ICommandHandler<RemoveHolidayEntryCommand, string>
{
    public async ValueTask<string> Handle(RemoveHolidayEntryCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string calendarRefId = command.HolidayCalendarRefId.Trim();
        string entryRefId = command.HolidayEntryRefId.Trim();

        var calendarId = await dbContext.HolidayCalendars
            .AsNoTracking()
            .Where(c => c.ReferenceId == calendarRefId)
            .Select(c => (Guid?)c.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Holiday calendar '{calendarRefId}' was not found.");

        var entry = await dbContext.HolidayEntries
            .FirstOrDefaultAsync(
                e => e.ReferenceId == entryRefId && e.HolidayCalendarId == calendarId,
                cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Holiday entry '{entryRefId}' was not found in calendar '{calendarRefId}'.");

        entry.Delete(MasterDataQueryHelpers.ResolveActor(currentUser));
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await HolidayCacheKeys.InvalidateCalendarAsync(cache, tenantAccessor, calendarId, cancellationToken).ConfigureAwait(false);
        return entry.ReferenceId;
    }
}

public sealed class RemoveHolidayEntryCommandValidator : AbstractValidator<RemoveHolidayEntryCommand>
{
    public RemoveHolidayEntryCommandValidator()
    {
        RuleFor(x => x.HolidayCalendarRefId).NotEmpty();
        RuleFor(x => x.HolidayEntryRefId).NotEmpty();
    }
}

public sealed class CloneHolidayCalendarYearCommandHandler(
    MasterDataDbContext dbContext,
    HybridCache? cache = null,
    IMultiTenantContextAccessor<AppTenantInfo>? tenantAccessor = null) : ICommandHandler<CloneHolidayCalendarYearCommand, CloneHolidayCalendarYearResultDto>
{
    public async ValueTask<CloneHolidayCalendarYearResultDto> Handle(
        CloneHolidayCalendarYearCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string sourceRefId = command.SourceHolidayCalendarRefId.Trim();
        string targetRefId = command.TargetHolidayCalendarRefId.Trim();

        var sourceCalendarId = await dbContext.HolidayCalendars
            .AsNoTracking()
            .Where(c => c.ReferenceId == sourceRefId)
            .Select(c => (Guid?)c.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Source holiday calendar '{sourceRefId}' was not found.");

        var targetCalendarId = await dbContext.HolidayCalendars
            .AsNoTracking()
            .Where(c => c.ReferenceId == targetRefId)
            .Select(c => (Guid?)c.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Target holiday calendar '{targetRefId}' was not found.");

        var sourceEntries = await dbContext.HolidayEntries
            .AsNoTracking()
            .Where(e => e.HolidayCalendarId == sourceCalendarId && e.Year == command.SourceYear)
            .OrderBy(e => e.HolidayDate)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var targetEntries = await dbContext.HolidayEntries
            .Where(e => e.HolidayCalendarId == targetCalendarId && e.Year == command.TargetYear)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var existingByDate = targetEntries.ToDictionary(e => e.HolidayDate);
        var processedTargetDates = new HashSet<DateOnly>();
        int yearDelta = command.TargetYear - command.SourceYear;

        int copiedCount = 0;
        int skippedCount = 0;
        int overwrittenCount = 0;

        foreach (var source in sourceEntries)
        {
            var targetDate = ShiftDateToYear(source.HolidayDate, command.TargetYear);
            if (!processedTargetDates.Add(targetDate))
            {
                skippedCount++;
                continue;
            }

            DateOnly? shiftedSubstituteFor = source.SubstituteForDate.HasValue
                ? ShiftDateToYear(
                    source.SubstituteForDate.Value,
                    Math.Clamp(source.SubstituteForDate.Value.Year + yearDelta, 1, 9999))
                : null;

            if (existingByDate.TryGetValue(targetDate, out var existing))
            {
                if (!command.OverwriteExisting)
                {
                    skippedCount++;
                    continue;
                }

                existing.Update(
                    source.Name,
                    source.InternationalName,
                    source.HolidayType,
                    shiftedSubstituteFor,
                    source.IsPaidByDefault);
                overwrittenCount++;
            }
            else
            {
                var cloned = HolidayEntry.Create(
                    targetCalendarId,
                    targetDate,
                    source.Name,
                    source.InternationalName,
                    source.HolidayType,
                    shiftedSubstituteFor,
                    source.IsPaidByDefault);
                await dbContext.HolidayEntries.AddAsync(cloned, cancellationToken).ConfigureAwait(false);
                copiedCount++;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await HolidayCacheKeys.InvalidateCalendarAsync(cache, tenantAccessor, targetCalendarId, cancellationToken).ConfigureAwait(false);

        return new CloneHolidayCalendarYearResultDto(copiedCount, skippedCount, overwrittenCount);
    }

    private static DateOnly ShiftDateToYear(DateOnly date, int targetYear) =>
        new(targetYear, date.Month, Math.Min(date.Day, DateTime.DaysInMonth(targetYear, date.Month)));
}

public sealed class CloneHolidayCalendarYearCommandValidator : AbstractValidator<CloneHolidayCalendarYearCommand>
{
    public CloneHolidayCalendarYearCommandValidator()
    {
        RuleFor(x => x.SourceHolidayCalendarRefId).NotEmpty();
        RuleFor(x => x.TargetHolidayCalendarRefId).NotEmpty();
        RuleFor(x => x.SourceYear).InclusiveBetween(1900, 9998);
        RuleFor(x => x.TargetYear).InclusiveBetween(1900, 9998);
        RuleFor(x => x)
            .Must(x => !string.Equals(x.SourceHolidayCalendarRefId?.Trim(), x.TargetHolidayCalendarRefId?.Trim(), StringComparison.Ordinal) || x.SourceYear != x.TargetYear)
            .WithMessage("Source and target calendar/year cannot be identical.");
    }
}
