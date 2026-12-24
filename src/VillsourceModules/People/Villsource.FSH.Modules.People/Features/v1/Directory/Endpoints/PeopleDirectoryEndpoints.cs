using FSH.Framework.Shared.Identity.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Villsource.FSH.Modules.People.Contracts.Authorization;
using Villsource.FSH.Modules.People.Contracts.Services;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;

namespace Villsource.FSH.Modules.People.Features.v1.Directory.Endpoints;

public static class PeopleDirectoryEndpoints
{
    public static IEndpointRouteBuilder MapPeopleDirectoryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/directory")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/persons/{personRefId}/effective-manager", async (
                string personRefId,
                string? legalEntityRefId,
                string? documentTypeCode,
                bool? fallbackToOuManager,
                bool? climbToFirstActive,
                DateTimeOffset? asOfUtc,
                IPeopleDirectoryService directoryService,
                CancellationToken cancellationToken) =>
            {
                var result = await directoryService.ResolveEffectiveManagerAsync(
                        personRefId,
                        legalEntityRefId,
                        documentTypeCode,
                        fallbackToOuManager ?? true,
                        climbToFirstActive ?? true,
                        asOfUtc,
                        cancellationToken)
                    .ConfigureAwait(false);

                return result is null ? Results.NotFound() : Results.Ok(result);
            })
            .RequirePermission(PeoplePermissions.Persons.View)
            .WithName("ResolvePersonEffectiveManager")
            .WithSummary("Resolve the effective human manager and active delegate workers for a person")
            .Produces<ResolvedHumanApproverDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/persons/{personRefId}/approval-chain", async (
                string personRefId,
                string? legalEntityRefId,
                string? documentTypeCode,
                int? maxDepth,
                bool? fallbackToOuManager,
                DateTimeOffset? asOfUtc,
                IPeopleDirectoryService directoryService,
                CancellationToken cancellationToken) =>
                Results.Ok(await directoryService.ResolveApprovalChainAsync(
                        personRefId,
                        legalEntityRefId,
                        documentTypeCode,
                        maxDepth ?? 15,
                        fallbackToOuManager ?? true,
                        asOfUtc,
                        cancellationToken)
                    .ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.Persons.View)
            .WithName("ResolvePersonApprovalChain")
            .WithSummary("Resolve multi-step upward human approval chain with active position delegations")
            .Produces<IReadOnlyList<ResolvedHumanApprovalStepDto>>(StatusCodes.Status200OK);

        group.MapGet("/persons/{personRefId}/direct-reports", async (
                string personRefId,
                string? legalEntityRefId,
                bool? includeActing,
                DateTimeOffset? asOfUtc,
                IPeopleDirectoryService directoryService,
                CancellationToken cancellationToken) =>
                Results.Ok(await directoryService.GetDirectReportWorkersAsync(
                        personRefId,
                        legalEntityRefId,
                        includeActing ?? false,
                        asOfUtc,
                        cancellationToken)
                    .ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.Persons.View)
            .WithName("GetPersonDirectReports")
            .WithSummary("Resolve direct report workers beneath a manager person")
            .Produces<IReadOnlyList<WorkerDirectoryDto>>(StatusCodes.Status200OK);

        return app;
    }
}
