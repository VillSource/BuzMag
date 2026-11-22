using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Commands;
using Villsource.Modules.CoreAi.Data;

namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Commands;

public sealed class RotateProviderApiKeyCommandHandler(
    CoreAiDbContext dbContext,
    IDataProtectionProvider dataProtectionProvider)
    : IRequestHandler<RotateProviderApiKeyCommand, string>
{
    public async ValueTask<string> Handle(
        RotateProviderApiKeyCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var entity = await dbContext.Providers
                         .FirstOrDefaultAsync(e => e.ReferenceId == request.RefId, cancellationToken)
                     ?? throw new NotFoundException($"Provider '{request.RefId}' was not found.");

        var (keyHint, keyEncrypted) = ApiKeyProtectionHelper.Protect(
            dataProtectionProvider: dataProtectionProvider,
            rawApiKey:              request.ApiKey);

        entity.RotateApiKey(keyHint: keyHint, keyEncrypted: keyEncrypted);

        await dbContext.SaveChangesAsync(cancellationToken: cancellationToken);
        return entity.ReferenceId;
    }
}
