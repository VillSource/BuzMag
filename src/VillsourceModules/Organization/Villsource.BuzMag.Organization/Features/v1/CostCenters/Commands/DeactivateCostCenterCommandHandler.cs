using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Organization.Contracts.v1.CostCenters.Commands;
using Villsource.BuzMag.Organization.Data;

namespace Villsource.BuzMag.Organization.Features.v1.CostCenters.Commands;

public sealed class DeactivateCostCenterCommandHandler(
    OrganizationDbContext dbContext)
    : IRequestHandler<DeactivateCostCenterCommand, string>
{
    public async ValueTask<string> Handle(
        DeactivateCostCenterCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var costCenter = await dbContext.CostCenters
                             .Include(c => c.Children.Where(child => !child.IsDeleted))
                             .FirstOrDefaultAsync(
                                 predicate: c => c.ReferenceId == request.RefId,
                                 cancellationToken: cancellationToken)
                         ?? throw new NotFoundException($"Cost center '{request.RefId}' was not found.");

        costCenter.Deactivate();

        await dbContext.SaveChangesAsync(cancellationToken: cancellationToken);

        return costCenter.ReferenceId;
    }
}

