using Mediator;

namespace Villsource.BuzMag.Elsa.Contracts.v1.Approval;

public record SubmitDecisionCommand(
    string ReviewerId,
    string ObjectId, 
    string InstanceId, 
    string Decision, 
    string? Note = null
) : ICommand<string>;