using System.Net;
using FSH.Framework.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Data;

namespace Villsource.BuzMag.Leave.Features.v1.Requests.Workflow;

internal static class LeaveWorkflowOutcomeHelper
{
    public static async Task SaveWithConcurrencyTranslationAsync(
        LeaveDbContext dbContext,
        CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new CustomException(
                "Concurrent balance update detected. Please retry.",
                [],
                HttpStatusCode.Conflict);
        }
    }
}
