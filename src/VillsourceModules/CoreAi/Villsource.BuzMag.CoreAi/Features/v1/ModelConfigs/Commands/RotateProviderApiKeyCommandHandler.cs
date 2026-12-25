using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.CoreAi.Contracts.v1.ModelConfigs.Commands;
using Villsource.BuzMag.CoreAi.Data;

namespace Villsource.BuzMag.CoreAi.Features.v1.ModelConfigs.Commands;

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
