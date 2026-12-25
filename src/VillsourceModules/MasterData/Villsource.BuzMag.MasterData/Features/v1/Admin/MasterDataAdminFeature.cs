using FluentValidation;
using FSH.Framework.Shared.Identity.Authorization;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.MasterData.Contracts.Authorization;
using Villsource.BuzMag.MasterData.Contracts.Documents;
using Villsource.BuzMag.MasterData.Contracts.Dtos.NumberSequences;
using Villsource.BuzMag.MasterData.Contracts.v1.Admin.Commands;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Data.Seed;

namespace Villsource.BuzMag.MasterData.Features.v1.Admin;

public sealed class SeedMasterDataDefaultsCommandHandler(
    MasterDataDbContext dbContext,
    IDocumentTypeRegistry? documentTypeRegistry = null)
    : ICommandHandler<SeedMasterDataDefaultsCommand, SeedMasterDataResultDto>
{
    public async ValueTask<SeedMasterDataResultDto> Handle(
        SeedMasterDataDefaultsCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return await MasterDataDefaultSeeder.SeedAllAsync(dbContext, cancellationToken, documentTypeRegistry).ConfigureAwait(false);
    }
}

public sealed class SeedMasterDataDefaultsCommandValidator : AbstractValidator<SeedMasterDataDefaultsCommand>;

public static class MasterDataAdminEndpoints
{
    public static IEndpointRouteBuilder MapMasterDataAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/admin")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/seed-defaults", async (ISender mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new SeedMasterDataDefaultsCommand(), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.Admin.SeedDefaults)
            .WithName("SeedMasterDataDefaults")
            .WithSummary("Seed ISO and default master data")
            .WithDescription("Idempotently seeds missing global ISO 4217 currencies, ISO 3166-1 countries, ISO 3166-2 world regions, ISO 639-1 languages, and tenant-scoped units of measure, conversions, tax codes, payment terms, payment methods, and default number sequence rules (including any module-registered IDocumentTypeProvider entries).")
            .Produces<SeedMasterDataResultDto>(StatusCodes.Status200OK, "application/json");

        return app;
    }
}
