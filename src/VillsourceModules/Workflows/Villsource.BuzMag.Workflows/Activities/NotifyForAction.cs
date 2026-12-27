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
        var existing = await db.Assignments.AsNoTracking().SingleOrDefaultAsync(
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
        bool inserting = document is null;
        if (document is null)
        {
            document = new WorkflowDocumentTask
            {
                InstanceId = workflow.Id, DefinitionId = Required(workflow.Workflow.Identity?.DefinitionId),
                WorkflowVersion = workflow.Workflow.Identity?.Version ?? 0,
                CorrelationId = correlation, SourceName = source, ObjectType = type,
                OwnerUserId = owner, InitiatorUserId = initiator,
                DocumentId = Required(DocumentId.GetOrDefault(context)), Title = Required(Title.GetOrDefault(context))
            };
        }

        var task = new WorkflowTask
        {
            InstanceId = workflow.Id, ActivityExecutionId = context.Id,
            DocumentTaskId = document.Id, DefinitionId = Required(workflow.Workflow.Identity?.DefinitionId),
            WorkflowVersion = workflow.Workflow.Identity?.Version ?? document.WorkflowVersion,
            CorrelationId = document.CorrelationId, SourceName = document.SourceName, ObjectType = document.ObjectType,
            DocumentId = Required(DocumentId.GetOrDefault(context) ?? document.DocumentId),
            DocumentNumber = DocumentNumber.GetOrDefault(context) ?? document.DocumentNumber,
            Title = Required(Title.GetOrDefault(context) ?? document.Title), Message = Message.GetOrDefault(context),
            SourceUrl = url, DocumentSnapshot = string.IsNullOrWhiteSpace(snapshot) ? null : snapshot,
            AssigneeUserId = UserId(AssigneeUserId.GetOrDefault(context)),
            InitiatorUserId = document.InitiatorUserId, OwnerUserId = document.OwnerUserId
        };
        if (task.Title.Length > 256 || task.Message?.Length > 1024)
            throw new InvalidOperationException("Notification title or message exceeds the inbox limit.");

        document.Assign(task);
        var assigned = UserActionLog.Lifecycle(task, "Assigned");
        db.Assignments.Add(task);
        db.UserActionLogs.Add(assigned);
        if (inserting)
        {
            // The assignment and both audit entries commit with the standalone document.
            if (!await db.TryInsertDocumentAsync(document, ct).ConfigureAwait(false))
            {
                // A parallel activity inserted this key first. Rebind only this branch.
                db.Entry(task).State = EntityState.Detached;
                var winner = await db.Documents(owner, initiator, correlation, source, type)
                    .SingleAsync(ct).ConfigureAwait(false);
                task.DocumentTaskId = winner.Id;
                winner.Assign(task);
                db.Assignments.Add(task);
                await db.SaveChangesAsync(ct).ConfigureAwait(false);
            }
        }
        else
        {
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
        TaskId.Set(context, task.Id.ToString());
    }

    private static Guid UserId(string? value) => Guid.TryParse(value, out var id) && id != Guid.Empty
        ? id : throw new InvalidOperationException("A valid identity user ID is required.");

    private static string Required(string? value) => !string.IsNullOrWhiteSpace(value)
        ? value.Trim() : throw new InvalidOperationException("Missing required task document or workflow information.");
}
