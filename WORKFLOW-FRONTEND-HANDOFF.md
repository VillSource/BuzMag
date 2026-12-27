# Frontend change request · Workflow document tracking

Please update **My Tasks** and **Awaiting My Action** for the new document lifecycle. Regenerate the Kubb client from the updated API's `/openapi/v1.json` if this client uses codegen. For a handwritten client, update the existing task types and API methods. Keep the current authentication and tenant headers.

## What changes for users

Submitting a document now creates a task immediately. Both the document owner and the workflow initiator can track it in **My Tasks**, even before a reviewer is assigned. **Notify For Action** updates that document with the reviewer, title, message and other details. A later review can change the reviewer again.

- **My Tasks** shows one row per submission. Use `taskId` as the stable row key. Refresh after successful submission, even if no notification arrives. The server groups by owner, initiator, correlation ID, source name and object type within the tenant.
- **Awaiting My Action** shows each actionable assignment for the signed-in reviewer. Key rows by `assignmentId`. Parallel assignments can have the same `taskId` and `instanceId`. Keep every row returned by the API.
- **My Tasks** prioritizes open assignments and then the most recent decision. An unanswered branch can disappear from the inbox without changing the recorded decision. A completed decision can lead to another pending review. Show `workflowStatus` as the latest document status from **Update Object Status**, separate from the review's `status`. For example, a completed review can have `workflowStatus` of `Rejected`. When null, show a dash or the source document’s status. Keep `status` for filtering and action controls.

## API changes

All routes use the prefix `/api/v1/workflows`.

| Operation ID | Method and path | Client behavior |
| --- | --- | --- |
| `ListMyWorkflowTasks` | GET `/tasks/my-tasks` | Optional case-sensitive `status` filter accepts `Pending`, `Completed` or `Cancelled`. Omit for all. |
| `ListWorkflowTasksAwaitingMyAction` | GET `/tasks/awaiting-my-action` | Use the server result for the actionable inbox and its count. |
| `ListWorkflowUserActions` | GET `/user-actions/{instanceId}` | Load current actions when opening a review. Use `eventName` as the distinct key and `action` as the submitted value. |
| `TriggerWorkflowUserAction` | POST `/user-actions` | Send `instanceId`, `action` and optional `payload` or `metadata`. Never send `taskId` or `assignmentId`. |

Both lists return a page with `items`, `totalCount`, `pageNumber`, `pageSize`, `totalPages`, `hasNext` and `hasPrevious`. Start at page 1 with 20 items. Maximum page size is 100.

### Render the new fields

Treat `assignmentId`, `activityExecutionId`, `assigneeUserId` and `message` as nullable. The following partial responses show the same row before and after assignment.

```json
{
  "taskId": "019430ab-8540-7000-91e8-b30220a84319",
  "instanceId": "wf-42",
  "documentNumber": "LV-42",
  "title": "LV-42",
  "status": "Pending",
  "workflowStatus": null,
  "assignmentId": null,
  "activityExecutionId": null,
  "assigneeUserId": null,
  "message": null
}
```

```json
{
  "taskId": "019430ab-8540-7000-91e8-b30220a84319",
  "instanceId": "wf-42",
  "documentNumber": "LV-42",
  "title": "Review leave request LV-42",
  "status": "Pending",
  "workflowStatus": "Submitted",
  "assignmentId": "019430ac-87cc-7000-a095-24f0dd6b2744",
  "activityExecutionId": "review-1",
  "assigneeUserId": "5687390e-53ad-4c12-a7cf-09cf580503f1",
  "message": "Please check the requested dates."
}
```

| Condition | Display |
| --- | --- |
| Pending and no assignee | **Awaiting assignment**. Skip reviewer lookup and hide decision buttons. This is a display label only. |
| Pending and assigned | Show reviewer and message when available. Offer decisions only for actions returned to the current reviewer. |
| Completed | Show `actionTaken`, `completedByUserId` and `closedAtUtc`. A rejection also completes a review. |
| Cancelled | Show `cancellationReason` and `closedAtUtc`. Only a confirmed forced cancellation sets this status. Never infer cancellation from an empty action list or a finished workflow. |

Use `documentNumber` or `documentId` for the document reference. Render `message` as plain text. Treat `documentSnapshot` as an optional JSON-encoded string and handle parsing errors. Only navigate to validated application-relative `sourceUrl` values.

## Actions and refresh

1. Gate lists with `Permissions.Workflows.Tasks.View`. Listing and executing actions require `Permissions.Workflows.UserActions.View` and `Permissions.Workflows.UserActions.Execute` respectively. Ownership alone grants tracking access.
2. Pass the selected row's instance and action together to the mutation, for example `{ "instanceId": "wf-42", "action": "Approve" }`. Disable repeat submissions while pending.
3. Check `dispatched` even on HTTP 200. When false, show “This action could not be applied. Refresh to see the current steps.” An outdated or ambiguous assignment can produce this response. Avoid automatic retries.
4. Refetch both task lists, their counts and the instance's actions after a decision. Invalidate the source detail too. Scope cache keys by tenant, user, list, filters and page. Clear stale task caches on rollout because the meaning of `taskId` changed.
5. Refresh on focus and on SignalR `NotificationCreated` with type `workflow.task`. The notification ID identifies an assignment. Use the API to load current data. The reviewer notification can arrive several seconds after submission. Owners may never receive that notification.

## Acceptance checks

- Owner and initiator see the same unassigned submission once. No reviewer request is made with a missing ID.
- Assignment updates the existing tracking row. A subsequent review changes its assignee while keeping its task ID.
- Parallel reviewers see only their own actionable steps. Multiple inbox rows sharing a document stay distinct.
- A false dispatch keeps the UI from reporting success. Completed, rejected and cancelled steps render correctly.
- Add route-mocked tests for these states and run the client type check.
