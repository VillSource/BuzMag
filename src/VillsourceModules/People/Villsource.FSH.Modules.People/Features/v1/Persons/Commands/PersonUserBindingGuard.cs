using FSH.Framework.Core.Exceptions;
using FSH.Modules.Identity.Contracts.Services;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Exceptions;
using Villsource.FSH.Modules.People.Data;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Commands;

internal static class PersonUserBindingGuard
{
    public static async Task<string> EnsureUserCanBindAsync(
        PeopleDbContext dbContext,
        IUserService userService,
        string userId,
        Guid? excludingPersonId,
        CancellationToken cancellationToken)
    {
        var normUserId = userId.Trim();
        var userExists = await userService.GetAsync(normUserId, cancellationToken).ConfigureAwait(false);
        if (userExists is null)
        {
            throw new NotFoundException($"Identity user '{normUserId}' was not found.");
        }

        var collision = excludingPersonId.HasValue
            ? await dbContext.Persons
                .AnyAsync(p => p.Id != excludingPersonId.Value && p.UserId == normUserId, cancellationToken)
                .ConfigureAwait(false)
            : await dbContext.Persons
                .AnyAsync(p => p.UserId == normUserId, cancellationToken)
                .ConfigureAwait(false);

        if (collision)
        {
            throw new ConflictException($"Identity user '{normUserId}' is already bound to another person.");
        }

        return normUserId;
    }
}
