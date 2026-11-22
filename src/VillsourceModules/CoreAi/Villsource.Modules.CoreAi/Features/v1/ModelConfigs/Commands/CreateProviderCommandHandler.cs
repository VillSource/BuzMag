using Mediator;
using Microsoft.AspNetCore.DataProtection;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Commands;
using Villsource.Modules.CoreAi.Data;
using Villsource.Modules.CoreAi.Domain.ModelConfigs;

namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Commands;

public sealed class CreateProviderCommandHandler(
    CoreAiDbContext dbContext,
    IDataProtectionProvider dataProtectionProvider)
    : IRequestHandler<CreateProviderCommand, string>
{
    public async ValueTask<string> Handle(
        CreateProviderCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var (keyHint, keyEncrypted) = ApiKeyProtectionHelper.Protect(
            dataProtectionProvider: dataProtectionProvider,
            rawApiKey:              request.ApiKey);

        var entity = Provider.Create(
            name:         request.Name,
            keyHint:      keyHint,
            keyEncrypted: keyEncrypted,
            baseUrl:      request.BaseUrl);

        await dbContext.Providers.AddAsync(entity: entity, cancellationToken: cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken: cancellationToken);

        return entity.ReferenceId;
    }
}