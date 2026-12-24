using Riok.Mapperly.Abstractions;
using Villsource.FSH.Modules.People.Contracts.v1.PositionAssignments;

namespace Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Endpoints;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class PositionAssignmentEndpointMapper
{
    [MapValue(nameof(UpdatePositionAssignmentCommand.SourceChannel), null)]
    [MapValue(nameof(UpdatePositionAssignmentCommand.SourceDocumentRef), null)]
    internal static partial UpdatePositionAssignmentCommand ToCommand(this UpdateAssignmentBody body, string assignmentRefId);

    [MapValue(nameof(EndPositionAssignmentCommand.SourceChannel), null)]
    [MapValue(nameof(EndPositionAssignmentCommand.SourceDocumentRef), null)]
    internal static partial EndPositionAssignmentCommand ToCommand(this EndAssignmentBody body, string assignmentRefId);
}
