using Villsource.BuzMag.Elsa.Contracts.Dtos;
using Villsource.BuzMag.Elsa.Contracts.v1.Approval;

namespace Villsource.BuzMag.Elsa.Contracts.Services;

public interface IApprovalGateway
{
    Task<StartWorkflowResult> StartNewWorkflowAsync(SubmitToApprovalCommand data,  CancellationToken cancellationToken = default);
}