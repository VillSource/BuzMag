using Mediator;

namespace Villsource.BuzMag.Elsa.Contracts.v1.Approval;

public record SubmitToApprovalCommand(
    string ObjectId,
    string ObjectName,
    string FlowDefinitionId,       
    string RequesterId,         
    DateTimeOffset RequestedOn,
    Dictionary<string, object> ContextData 
) : ICommand<string>;