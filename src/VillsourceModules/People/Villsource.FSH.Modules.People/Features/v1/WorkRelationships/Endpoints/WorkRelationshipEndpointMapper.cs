using Riok.Mapperly.Abstractions;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Endpoints;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class WorkRelationshipEndpointMapper
{
    internal static partial RehireWorkerCommand ToRehireCommand(this RehireBody body, string workRelationshipRefId);

    [MapValue(nameof(UpdateWorkRelationshipTermsCommand.SourceChannel), null)]
    [MapValue(nameof(UpdateWorkRelationshipTermsCommand.SourceDocumentRef), null)]
    internal static partial UpdateWorkRelationshipTermsCommand ToUpdateTermsCommand(this UpdateTermsBody body, string workRelationshipRefId);

    internal static partial ConfirmProbationCommand ToConfirmProbationCommand(this EffectiveTransitionBody body, string workRelationshipRefId);

    [MapValue(nameof(ExtendProbationCommand.SourceChannel), null)]
    [MapValue(nameof(ExtendProbationCommand.SourceDocumentRef), null)]
    internal static partial ExtendProbationCommand ToExtendProbationCommand(this ExtendProbationBody body, string workRelationshipRefId);

    internal static partial StartLeaveOfAbsenceCommand ToStartLeaveCommand(this EffectiveTransitionBody body, string workRelationshipRefId);

    internal static partial ReturnFromLeaveCommand ToReturnFromLeaveCommand(this EffectiveTransitionBody body, string workRelationshipRefId);

    internal static partial SuspendWorkerCommand ToSuspendCommand(this EffectiveTransitionBody body, string workRelationshipRefId);

    internal static partial ReinstateWorkerCommand ToReinstateCommand(this EffectiveTransitionBody body, string workRelationshipRefId);

    internal static partial TerminateWorkerCommand ToTerminateCommand(this TerminateBody body, string workRelationshipRefId);
}
