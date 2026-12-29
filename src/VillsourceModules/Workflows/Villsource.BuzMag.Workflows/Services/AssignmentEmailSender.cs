using System.Net;
using System.Net.Mail;
using Elsa.Workflows;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Filters;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Mailing;
using FSH.Framework.Mailing.Services;
using FSH.Framework.Shared.Multitenancy;
using FSH.Modules.Identity.Contracts.DTOs;
using FSH.Modules.Identity.Contracts.Services;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Domain.Tasks;
using Villsource.BuzMag.Workflows.Features.v1.Tasks.Specifications;
using Villsource.BuzMag.Workflows.Jobs;

namespace Villsource.BuzMag.Workflows.Services;

internal sealed class AssignmentEmailSender(
    WorkflowsDbContext db,
    IMultiTenantContextAccessor<AppTenantInfo> tenant,
    IWorkflowInstanceStore instances,
    IUserProfileService profiles,
    IMailService mail,
    IBackgroundJobClient jobs,
    ILogger<AssignmentEmailSender> logger)
{
    internal async Task SendAsync(string tenantId, Guid assignmentId, Guid assigneeId, CancellationToken ct)
    {
        if (tenant.MultiTenantContext.TenantInfo?.Id != tenantId)
        {
            throw new InvalidOperationException("Workflow assignment tenant mismatch.");
        }

        AssignmentEmailDelivery? delivery = await db.AssignmentEmails
            .SingleOrDefaultAsync(d => d.AssignmentId == assignmentId, ct).ConfigureAwait(false);
        if (delivery is { CanSend: false })
        {
            return;
        }

        MailRequest? message = await PrepareAsync(tenantId, assignmentId, assigneeId, ct).ConfigureAwait(false);
        if (message is null)
        {
            return;
        }

        if (delivery is null)
        {
            delivery = new AssignmentEmailDelivery { TenantId = tenantId, AssignmentId = assignmentId };
            db.AssignmentEmails.Add(delivery);
        }

        delivery.BeginAttempt();
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await mail.SendAsync(message, ct).ConfigureAwait(false);
        delivery.MarkSent();
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    private async Task<MailRequest?> PrepareAsync(string tenantId, Guid assignmentId, Guid assigneeId, CancellationToken ct)
    {
        IQueryable<WorkflowTaskAssignment> current = db.WorkflowTaskAssignments.AsNoTracking().CurrentReviews()
            .Where(a => a.Id == assignmentId && a.AssigneeUserId == assigneeId);
        var candidate = await current.Select(a => new { a.InstanceId, a.AttemptId })
            .SingleOrDefaultAsync(ct).ConfigureAwait(false);
        if (candidate is null || DeferIfClaimed(candidate.AttemptId, tenantId, assignmentId, assigneeId))
        {
            return null;
        }

        string? address = await GetRecipientAsync(assigneeId, ct).ConfigureAwait(false);
        if (address is null)
        {
            logger.LogWarning("No active email recipient for workflow assignment {AssignmentId}", assignmentId);
            return null;
        }

        // Elsa may have completed a competing branch since the last worker pass.
        var instance = await instances.FindAsync(new WorkflowInstanceFilter { Id = candidate.InstanceId }, ct)
            .ConfigureAwait(false) ?? throw new InvalidOperationException("Cannot verify the current workflow wait.");
        if (instance.Status == WorkflowStatus.Finished ||
            instance.SubStatus is WorkflowSubStatus.Cancelled or WorkflowSubStatus.Faulted ||
            !WorkflowTaskSync.IsWaiting(instance, assignmentId))
        {
            return null;
        }

        // Recheck after external lookups. Project only the fields intended for email.
        var review = await current.Where(a => a.InstanceId == candidate.InstanceId)
            .Select(a => new { a.AttemptId, a.ReferenceId, Title = a.TitleOverride ?? a.WorkflowTask.Title, a.Message })
            .SingleOrDefaultAsync(ct).ConfigureAwait(false);
        if (review is null || DeferIfClaimed(review.AttemptId, tenantId, assignmentId, assigneeId))
        {
            return null;
        }

        return CreateMessage(address, review.ReferenceId, review.Title, review.Message);
    }

    private bool DeferIfClaimed(Guid? attemptId, string tenantId, Guid assignmentId, Guid assigneeId)
    {
        if (attemptId is null)
        {
            return false;
        }

        // A response can roll back. Wait for reconciliation without using a send attempt.
        string jobId = jobs.Schedule<AssignmentEmailJob>(job =>
            job.SendAsync(tenantId, assignmentId, assigneeId, CancellationToken.None), TimeSpan.FromSeconds(30));
        if (string.IsNullOrEmpty(jobId))
        {
            throw new InvalidOperationException("Unable to defer workflow assignment email.");
        }

        return true;
    }

    private async Task<string?> GetRecipientAsync(Guid assigneeId, CancellationToken ct)
    {
        try
        {
            UserDto user = await profiles.GetAsync(assigneeId.ToString(), ct).ConfigureAwait(false);
            return user.IsActive && MailAddress.TryCreate(user.Email, out MailAddress? address)
                ? address.Address
                : null;
        }
        catch (NotFoundException)
        {
            return null;
        }
    }

    private static MailRequest CreateMessage(string address, string reference, string documentTitle, string? note)
    {
        string title = WebUtility.HtmlEncode(documentTitle);
        string message = string.IsNullOrWhiteSpace(note)
            ? string.Empty
            : $"<p>{WebUtility.HtmlEncode(note)}</p>";
        string body = $"""
            <p>Your action is required on <strong>{title}</strong>.</p>
            {message}
            <p>Open <strong>Awaiting Action</strong> in BuzMag to review the document.</p>
            <p>Review reference: {WebUtility.HtmlEncode(reference)}</p>
            """;
        return new MailRequest([address], "BuzMag review requires your action", body);
    }
}
