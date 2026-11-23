using Riok.Mapperly.Abstractions;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Commands;
using Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Endpoints;

namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class ModelConfigRequestMapper
{
    internal static partial UpdateProviderCommand ToCommand(
        this UpdateProviderRequest request,
        string refId);

    internal static partial RotateProviderApiKeyCommand ToCommand(
        this RotateProviderApiKeyRequest request,
        string refId);

    internal static partial SetProviderActiveCommand ToCommand(
        this SetProviderActiveRequest request,
        string refId);

    internal static partial AddModelCommand ToCommand(
        this AddModelRequest request,
        string providerRefId);

    internal static partial UpdateModelCommand ToCommand(
        this UpdateModelRequest request,
        string providerRefId,
        string modelRefId);
}