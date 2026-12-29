using System.Text.Json;
using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Workflows.Constants;
using Villsource.BuzMag.Workflows.Contracts.Constants;
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Domain.Tasks;

namespace Villsource.BuzMag.Workflows.Activities;

[Activity(Version = 1, Namespace = "Villsource.BuzMag.Workflows", Category = WorkflowActivityConstants.Category,
    DisplayName = "Notify For Action", Description = "Assign a document and bind TaskId to the following User Action waits.",
    Kind = ActivityKind.Task)]
public sealed class NotifyForAction : CodeActivity
{
    [Input] public Input<string> AssigneeUserId { get; set; } = default!;
    [Input(Description = "Defaults to the submitted document. Required for standalone workflows.")] public Input<string?> OwnerUserId { get; set; } = default!;
    [Input(Description = "Defaults to the submitted document. Required for standalone workflows.")] public Input<string?> InitiatorUserId { get; set; } = default!;
    [Input(Description = "Defaults to the submitted document. Required for standalone workflows.")] public Input<string?> DocumentId { get; set; } = default!;
    [Input] public Input<string?> DocumentNumber { get; set; } = default!;
    [Input] public Input<string?> SourceName { get; set; } = default!;
    [Input] public Input<string?> ObjectType { get; set; } = default!;
    [Input] public Input<string?> SourceUrl { get; set; } = default!;
    [Input(Description = "Defaults to the submitted document. Required for standalone workflows.")] public Input<string?> Title { get; set; } = default!;
    [Input] public Input<string?> Message { get; set; } = default!;
    [Input(Description = "Optional JSON object containing selected document fields (up to 64 KiB).")]
    public Input<string?> DocumentSnapshot { get; set; } = default!;
    [Output] public Output<string> TaskId { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var db = context.GetRequiredService<WorkflowsDbContext>();
        var workflow = context.WorkflowExecutionContext;
        var ct = context.CancellationToken;
        var existing = await db.WorkflowTaskAssignments.AsNoTracking().SingleOrDefaultAsync(
            t => t.InstanceId == workflow.Id && t.ActivityExecutionId == context.Id, ct).ConfigureAwait(false);
        if (existing is not null)
        {
            TaskId.Set(context, existing.Id.ToString());
            return;
        }

        string? snapshot = DocumentSnapshot.GetOrDefault(context);
        if (!string.IsNullOrWhiteSpace(snapshot))
        {
            if (System.Text.Encoding.UTF8.GetByteCount(snapshot) > 65536)
                throw new InvalidOperationException("Document snapshot exceeds 64 KiB.");
            using var json = JsonDocument.Parse(snapshot);
            if (json.RootElement.ValueKind != JsonValueKind.Object)
                throw new InvalidOperationException("Document snapshot must be a JSON object.");
        }

        string? url = SourceUrl.GetOrDefault(context);
        if (url is not null && (url.Length > 512 || !url.StartsWith('/') || url.StartsWith("//", StringComparison.Ordinal) || url.Contains('\\', StringComparison.Ordinal)))
            throw new InvalidOperationException("Use an application-relative document URL.");

        // The submission identity survives Elsa resumes, even when the acting user changes.
        string? Property(string key) => workflow.Properties.TryGetValue(key, out var value) ? value?.ToString() : null;
        Guid owner = UserId(Property("documentOwner") ?? OwnerUserId.GetOrDefault(context));
        Guid initiator = UserId(Property("documentInitiator") ?? InitiatorUserId.GetOrDefault(context));
        string source = Required(Property("documentSource") ?? SourceName.GetOrDefault(context) ??
            UpdateObjectStatusActivity.TryResolveWorkflowValue(context, WorkflowInputKeys.SourceName));
        string type = Required(Property("documentType") ?? ObjectType.GetOrDefault(context) ??
            UpdateObjectStatusActivity.TryResolveWorkflowValue(context, WorkflowInputKeys.ObjectType));
        string correlation = workflow.CorrelationId ?? workflow.Id;
        var document = await db.Documents(owner, initiator, correlation, source, type)
            .SingleOrDefaultAsync(ct).ConfigureAwait(false);
        string definition = Required(workflow.Workflow.Identity?.DefinitionId);
        int version = workflow.Workflow.Identity?.Version ?? document?.WorkflowVersion ?? 0;
        string documentId = Required(DocumentId.GetOrDefault(context) ?? document?.DocumentId);
        string? number = DocumentNumber.GetOrDefault(context) ?? document?.DocumentNumber;
        string title = Required(Title.GetOrDefault(context) ?? document?.Title);
        string? message = Message.GetOrDefault(context);
        Guid assignee = UserId(AssigneeUserId.GetOrDefault(context));
        if (title.Length > 256 || message?.Length > 1024)
        {
            throw new InvalidOperationException("Notification title or message exceeds the inbox limit.");
        }

        bool inserting = document is null;
        if (document is null)
        {
            document = new WorkflowTask
            {
                InstanceId = workflow.Id, DefinitionId = definition, WorkflowVersion = version,
                CorrelationId = correlation, SourceName = source, ObjectType = type,
                OwnerUserId = owner, InitiatorUserId = initiator,
                DocumentId = documentId, DocumentNumber = number, Title = title
            };
        }

        WorkflowTaskAssignment AddReview(WorkflowTask parent)
        {
            parent.BeginReview(workflow.Id, definition, version);
            var review = new WorkflowTaskAssignment
            {
                WorkflowTask = parent,
                InstanceId = workflow.Id,
                ActivityExecutionId = context.Id,
                AssigneeUserId = assignee,
                DocumentIdOverride = documentId == parent.DocumentId ? null : documentId,
                DocumentNumberOverride = number == parent.DocumentNumber ? null : number,
                TitleOverride = title == parent.Title ? null : title,
                Message = message,
                SourceUrl = url,
                DocumentSnapshot = string.IsNullOrWhiteSpace(snapshot) ? null : snapshot
            };
            db.WorkflowTaskAssignments.Add(review);
            return review;
        }

        var assignment = AddReview(document);
        var assigned = UserActionLog.Lifecycle(assignment, "Assigned");
        db.UserActionLogs.Add(assigned);
        if (inserting)
        {
            if (!await db.TryInsertDocumentAsync(document, ct).ConfigureAwait(false))
            {
                // A parallel branch created the task. Recompute overrides against its values.
                db.Entry(assignment).State = EntityState.Detached;
                db.Entry(assigned).State = EntityState.Detached;
                var winner = await db.Documents(owner, initiator, correlation, source, type)
                    .SingleAsync(ct).ConfigureAwait(false);
                assignment = AddReview(winner);
                db.UserActionLogs.Add(UserActionLog.Lifecycle(assignment, "Assigned"));
                await db.SaveChangesAsync(ct).ConfigureAwait(false);
            }
        }
        else
        {
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }

        // Existing Elsa definitions bind this output to the assignment bookmark.
        TaskId.Set(context, assignment.Id.ToString());
    }

    private static Guid UserId(string? value) => Guid.TryParse(value, out var id) && id != Guid.Empty
        ? id : throw new InvalidOperationException("A valid identity user ID is required.");

    private static string Required(string? value) => !string.IsNullOrWhiteSpace(value)
        ? value.Trim() : throw new InvalidOperationException("Missing required task document or workflow information.");
}
