using Riok.Mapperly.Abstractions;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Endpoints;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class PersonEndpointMapper
{
    [MapValue(nameof(UpdatePersonContactProfileCommand.SourceChannel), null)]
    [MapValue(nameof(UpdatePersonContactProfileCommand.SourceDocumentRef), null)]
    internal static partial UpdatePersonContactProfileCommand ToCommand(this UpdatePersonContactRequest request, string personRefId);

    [MapValue(nameof(ChangePersonLegalNameCommand.SourceChannel), null)]
    [MapValue(nameof(ChangePersonLegalNameCommand.SourceDocumentRef), null)]
    internal static partial ChangePersonLegalNameCommand ToCommand(this ChangePersonLegalNameRequest request, string personRefId);

    [MapValue(nameof(UpdatePersonSensitiveProfileCommand.SourceChannel), null)]
    [MapValue(nameof(UpdatePersonSensitiveProfileCommand.SourceDocumentRef), null)]
    internal static partial UpdatePersonSensitiveProfileCommand ToCommand(this UpdatePersonSensitiveRequest request, string personRefId);

    internal static partial UpsertPersonIdentificationCommand ToCommand(this UpsertIdentificationRequest request, string personRefId);

    internal static partial UpsertEmergencyContactCommand ToCommand(this UpsertEmergencyContactRequest request, string personRefId);

    internal static partial BindPersonUserCommand ToCommand(this BindUserRequest request, string personRefId);
}
