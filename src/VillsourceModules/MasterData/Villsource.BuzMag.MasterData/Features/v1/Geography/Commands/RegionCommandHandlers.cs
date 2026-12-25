using System.Net;
using FluentValidation;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.v1.Geography;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.Geography;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.Geography.Commands;

public sealed class CreateRegionCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<CreateRegionCommand, string>
{
    public async ValueTask<string> Handle(CreateRegionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string countryCode = command.CountryCode.Trim().ToUpperInvariant();
        var country = await dbContext.Countries.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Alpha2Code == countryCode, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Country '{countryCode}' was not found.");

        string code = command.Code.Trim().ToUpperInvariant();
        if (await dbContext.Regions.AnyAsync(r => r.Code == code, cancellationToken).ConfigureAwait(false))
            throw new CustomException($"Region code '{code}' already exists.", [], HttpStatusCode.Conflict);

        Guid? parentId = null;
        if (!string.IsNullOrWhiteSpace(command.ParentRegionCode))
        {
            string parentCode = command.ParentRegionCode.Trim().ToUpperInvariant();
            var parent = await dbContext.Regions.AsNoTracking()
                .Where(r => r.Code == parentCode)
                .Select(r => new { r.Id, r.CountryId })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false)
                ?? throw new NotFoundException($"Parent region '{parentCode}' was not found.");

            if (parent.CountryId != country.Id)
            {
                throw new InvalidOperationException("Parent region must belong to the same country.");
            }

            parentId = parent.Id;
        }

        var e = Region.Create(country.Id, code, command.Name, command.InternationalName, RegionType.FromKey(command.RegionType), parentId, command.PostalCodePrefix, command.SortOrder, false, command.IsActive);
        await dbContext.Regions.AddAsync(e, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class CreateRegionCommandValidator : AbstractValidator<CreateRegionCommand>
{
    public CreateRegionCommandValidator()
    {
        RuleFor(x => x.CountryCode).NotEmpty().Length(2);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.InternationalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.RegionType).Must(RegionType.IsValidKey);
    }
}

public sealed class UpdateRegionCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<UpdateRegionCommand, string>
{
    private const int MaxHierarchyDepth = 32;

    public async ValueTask<string> Handle(UpdateRegionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.Regions.FirstOrDefaultAsync(r => r.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Region '{code}' was not found.");

        Guid? parentId = null;
        if (!string.IsNullOrWhiteSpace(command.ParentRegionCode))
        {
            string parentCode = command.ParentRegionCode.Trim().ToUpperInvariant();
            var parent = await dbContext.Regions.AsNoTracking()
                .Where(r => r.Code == parentCode)
                .Select(r => new { r.Id, r.CountryId, r.ParentRegionId })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false)
                ?? throw new NotFoundException($"Parent region '{parentCode}' was not found.");

            if (parent.CountryId != e.CountryId)
                throw new InvalidOperationException("Parent region must belong to the same country.");
            if (parent.Id == e.Id)
                throw new InvalidOperationException("A region cannot be its own parent.");

            Guid? cursor = parent.ParentRegionId;
            int depth = 0;
            while (cursor.HasValue && depth < MaxHierarchyDepth)
            {
                if (cursor.Value == e.Id)
                    throw new InvalidOperationException("Setting this parent region would create a circular hierarchy.");

                cursor = await dbContext.Regions.AsNoTracking()
                    .Where(r => r.Id == cursor.Value)
                    .Select(r => r.ParentRegionId)
                    .FirstOrDefaultAsync(cancellationToken)
                    .ConfigureAwait(false);
                depth++;
            }

            parentId = parent.Id;
        }

        e.Update(command.Name, command.InternationalName, RegionType.FromKey(command.RegionType), parentId, command.PostalCodePrefix, command.SortOrder);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class UpdateRegionCommandValidator : AbstractValidator<UpdateRegionCommand>
{
    public UpdateRegionCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.InternationalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.RegionType).Must(RegionType.IsValidKey);
    }
}

public sealed class ActivateRegionCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<ActivateRegionCommand, string>
{
    public async ValueTask<string> Handle(ActivateRegionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.Regions.FirstOrDefaultAsync(r => r.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Region '{code}' was not found.");
        e.Activate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class ActivateRegionCommandValidator : AbstractValidator<ActivateRegionCommand>
{
    public ActivateRegionCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
}

public sealed class DeactivateRegionCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<DeactivateRegionCommand, string>
{
    public async ValueTask<string> Handle(DeactivateRegionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.Regions.FirstOrDefaultAsync(r => r.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Region '{code}' was not found.");
        e.Deactivate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class DeactivateRegionCommandValidator : AbstractValidator<DeactivateRegionCommand>
{
    public DeactivateRegionCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
}

public sealed class DeleteRegionCommandHandler(
    MasterDataDbContext dbContext,
    ICurrentUser? currentUser = null) : ICommandHandler<DeleteRegionCommand, string>
{
    public async ValueTask<string> Handle(DeleteRegionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.Regions.FirstOrDefaultAsync(r => r.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Region '{code}' was not found.");

        bool hasChildren = await dbContext.Regions.AsNoTracking()
            .AnyAsync(r => r.ParentRegionId == e.Id, cancellationToken)
            .ConfigureAwait(false);
        if (hasChildren)
        {
            throw new InvalidOperationException($"Region '{e.Code}' still has child regions and cannot be deleted.");
        }

        e.Delete(MasterDataQueryHelpers.ResolveActor(currentUser));
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class DeleteRegionCommandValidator : AbstractValidator<DeleteRegionCommand>
{
    public DeleteRegionCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
}
