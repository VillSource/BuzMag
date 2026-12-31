using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using Integration.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Data;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Domain.Specs;
using Villsource.BuzMag.Approval.Domain.ValueObjects;

namespace Integration.Tests.Tests.Approval;

[Collection(FshCollectionDefinition.Name)]
public sealed class ApprovalEndpointsIntegrationTests
{
    private const string ApprovalBasePath = "/api/v1/approvals";

    private readonly FshWebApplicationFactory _factory;
    private readonly AuthHelper _auth;

    public ApprovalEndpointsIntegrationTests(FshWebApplicationFactory factory)
    {
        _factory = factory;
        _auth = new AuthHelper(factory);
    }

    [Fact]
    public async Task All_Approval_Read_And_Write_Endpoints_Succeed_Against_PostgreSql()
    {
        TokenResult token = await _auth.GetRootAdminTokenAsync();
        string adminUserId = ExtractUserId(token.AccessToken);

        using HttpClient client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        client.DefaultRequestHeaders.Add("tenant", TestConstants.RootTenantId);

        // Seed two documents via domain aggregate + ApprovalDbContext:
        // 1) An active self-submitted document with a pending stage/review assigned to adminUserId
        // 2) An on-behalf active document for testing submitted-for-me + withdraw
        (string doc1RefId, string doc1No, string doc1WorkflowId, string doc2RefId) =
            await SeedDocumentsAsync(adminUserId);

        // 1. GET /documents/my-submissions (hits ProjectToSummaryRows + LoadPendingReviewerNamesAsync Contains!)
        await AssertOkAsync(client, $"{ApprovalBasePath}/documents/my-submissions?pageNumber=1&pageSize=20");
        await AssertOkAsync(client, $"{ApprovalBasePath}/documents/my-submissions?scope=Self&keyword=Leave&source=Leave&documentType=LEAVE_REQUEST&status=InReview");
        await AssertOkAsync(client, $"{ApprovalBasePath}/documents/my-submissions?scope=OnBehalfOfOthers");

        // 2. GET /documents/submitted-for-me
        await AssertOkAsync(client, $"{ApprovalBasePath}/documents/submitted-for-me?pageNumber=1&pageSize=20");
        await AssertOkAsync(client, $"{ApprovalBasePath}/documents/submitted-for-me?keyword=Leave&source=Leave&documentType=LEAVE_REQUEST&status=InReview");

        // 3. GET /documents/by-source/{source}/{documentType}/{documentNo}
        await AssertOkAsync(client, $"{ApprovalBasePath}/documents/by-source/Leave/LEAVE_REQUEST/{doc1No}");

        // 4. GET /documents/{documentRefId}
        await AssertOkAsync(client, $"{ApprovalBasePath}/documents/{doc1RefId}");

        // 4b. GET /documents/{invalidTooLongRefId} -> 404 (not 500)
        HttpResponseMessage notFoundResp = await client.GetAsync($"{ApprovalBasePath}/documents/definitely-longer-than-11-chars");
        string notFoundBody = await notFoundResp.Content.ReadAsStringAsync();
        notFoundResp.StatusCode.ShouldBe(HttpStatusCode.NotFound, notFoundBody);

        // 5. GET /documents/{documentRefId}/logs
        await AssertOkAsync(client, $"{ApprovalBasePath}/documents/{doc1RefId}/logs");

        // 6. GET /documents/{documentRefId}/actions
        await AssertOkAsync(client, $"{ApprovalBasePath}/documents/{doc1RefId}/actions");

        // 7. GET /inbox/count
        await AssertOkAsync(client, $"{ApprovalBasePath}/inbox/count");

        // 8. GET /inbox
        await AssertOkAsync(client, $"{ApprovalBasePath}/inbox?pageNumber=1&pageSize=20");
        await AssertOkAsync(client, $"{ApprovalBasePath}/inbox?keyword=Leave&source=Leave&documentType=LEAVE_REQUEST&overdueOnly=true");

        // 9. GET /inbox/history
        await AssertOkAsync(client, $"{ApprovalBasePath}/inbox/history?pageNumber=1&pageSize=20");
        await AssertOkAsync(client, $"{ApprovalBasePath}/inbox/history?keyword=Leave&source=Leave&documentType=LEAVE_REQUEST&status=InReview&reviewStatus=Pending&overdueOnly=true");

        // 10. POST /documents/{documentRefId}/comments
        HttpResponseMessage commentResp = await client.PostAsJsonAsync(
            $"{ApprovalBasePath}/documents/{doc1RefId}/comments",
            new { comment = "Integration test review comment" });
        string commentBody = await commentResp.Content.ReadAsStringAsync();
        commentResp.StatusCode.ShouldBe(HttpStatusCode.OK, commentBody);

        // 11. POST /documents/{documentRefId}/actions (Approve)
        using var actionReq = new HttpRequestMessage(HttpMethod.Post, $"{ApprovalBasePath}/documents/{doc1RefId}/actions");
        actionReq.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        actionReq.Content = JsonContent.Create(new
        {
            action = "Approve",
            comment = "Looks good",
        });
        HttpResponseMessage actionResp = await client.SendAsync(actionReq);
        string actionBody = await actionResp.Content.ReadAsStringAsync();
        actionResp.StatusCode.ShouldBe(HttpStatusCode.OK, actionBody);

        // 12. POST /documents/{doc2RefId}/withdraw
        HttpResponseMessage withdrawResp = await client.PostAsJsonAsync(
            $"{ApprovalBasePath}/documents/{doc2RefId}/withdraw",
            new { reason = "No longer needed" });
        string withdrawBody = await withdrawResp.Content.ReadAsStringAsync();
        withdrawResp.StatusCode.ShouldBe(HttpStatusCode.OK, withdrawBody);

        // 13. Exercise IApprovalRuntimeBridge operations against PostgreSQL
        await ExerciseRuntimeBridgeAsync(doc1WorkflowId, adminUserId);

        // 14. Re-query inbox, inbox history, submissions, detail, and logs AFTER action, escalation, and completion
        await AssertOkAsync(client, $"{ApprovalBasePath}/inbox?pageNumber=1&pageSize=20");
        await AssertOkAsync(client, $"{ApprovalBasePath}/inbox/history?pageNumber=1&pageSize=20");
        await AssertOkAsync(client, $"{ApprovalBasePath}/inbox/history?status=Approved&reviewStatus=Reviewed");
        await AssertOkAsync(client, $"{ApprovalBasePath}/documents/my-submissions?pageNumber=1&pageSize=20");
        await AssertOkAsync(client, $"{ApprovalBasePath}/documents/{doc1RefId}");
        await AssertOkAsync(client, $"{ApprovalBasePath}/documents/{doc1RefId}/logs");
        await AssertOkAsync(client, $"{ApprovalBasePath}/documents/{doc1RefId}/actions");

        // 15. Verify OpenAPI document still generates cleanly with Vogen types in Approval assembly
        await AssertOkAsync(client, "/openapi/v1.json");
    }

    private async Task<(string Doc1RefId, string Doc1No, string Doc1WorkflowId, string Doc2RefId)> SeedDocumentsAsync(
        string adminUserId)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        SetRootTenant(scope);

        ApprovalDbContext dbContext = scope.ServiceProvider.GetRequiredService<ApprovalDbContext>();

        string suffix = Guid.NewGuid().ToString("N")[..8];
        string doc1No = $"LV-{suffix}-1";
        string doc1WorkflowId = $"wf-{suffix}-1";

        using JsonDocument payload1 = JsonDocument.Parse("""{"days":2,"reason":"Vacation"}""");
        using JsonDocument allowedActions = JsonDocument.Parse("""
            [
              {"action":"Approve","isCustom":false,"metadata":{"label":"Approve","variant":"primary","order":10,"requiresComment":false,"fields":[]}},
              {"action":"Reject","isCustom":false,"metadata":{"label":"Reject","variant":"destructive","order":20,"requiresComment":true,"fields":[]}}
            ]
            """);
        using JsonDocument shortCircuit = JsonDocument.Parse("""["Reject"]""");

        ApprovalDocument doc1 = ApprovalDocument.Submit(SubmitApprovalDocumentSpec.Create(
            source: ApprovalSourceIdentity.Create("Leave", "LEAVE_REQUEST", doc1No),
            attemptNo: 1,
            title: $"Leave Request {doc1No}",
            anchor: ApprovalAnchor.Create("PER00000001", adminUserId, "Root Admin"),
            initiator: ApprovalActor.RequiredUser(adminUserId, "PER00000001", "Root Admin"),
            payload: payload1,
            workflow: ApprovalWorkflowRef.Create("simple-approval", doc1WorkflowId),
            submittedAtUtc: DateTimeOffset.UtcNow));

        ApprovalStage stage1 = doc1.OpenStage(
            OpenApprovalStageSpec.Create(
                stageName: "Manager Approval",
                quorum: StageQuorum.ForApprovers(ApprovalStageMode.Single, 1),
                shortCircuitActions: shortCircuit,
                allowedActions: allowedActions,
                allowWithdrawal: true,
                bookmarkId: "bm-stage-1",
                dueAtUtc: DateTimeOffset.UtcNow.AddHours(24)),
            DateTimeOffset.UtcNow);

        doc1.AssignReviewer(
            stage1,
            ReviewerAssignment.Create(adminUserId, "Root Admin", "DirectUser", "PER00000001"),
            stage1.DueAtUtc,
            DateTimeOffset.UtcNow);

        string doc2No = $"LV-{suffix}-2";
        using JsonDocument payload2 = JsonDocument.Parse("""{"days":1,"reason":"Personal"}""");
        ApprovalDocument doc2 = ApprovalDocument.Submit(SubmitApprovalDocumentSpec.Create(
            source: ApprovalSourceIdentity.Create("Leave", "LEAVE_REQUEST", doc2No),
            attemptNo: 1,
            title: $"Leave Request {doc2No}",
            anchor: ApprovalAnchor.Create("PER00000002", adminUserId, "Root Admin Subject"),
            initiator: ApprovalActor.RequiredUser(adminUserId, "PER00000003", "Delegate Initiator"),
            payload: payload2,
            workflow: ApprovalWorkflowRef.Create("simple-approval", $"wf-{suffix}-2"),
            submittedAtUtc: DateTimeOffset.UtcNow,
            isOnBehalf: true));

        ApprovalStage stage2 = doc2.OpenStage(
            OpenApprovalStageSpec.Create(
                stageName: "Manager Approval",
                quorum: StageQuorum.ForApprovers(ApprovalStageMode.Single, 1),
                shortCircuitActions: shortCircuit,
                allowedActions: allowedActions,
                allowWithdrawal: true),
            DateTimeOffset.UtcNow);

        doc2.AssignReviewer(
            stage2,
            ReviewerAssignment.Create(adminUserId, "Root Admin", "DirectUser", "PER00000001"),
            null,
            DateTimeOffset.UtcNow);

        dbContext.ApprovalDocuments.AddRange(doc1, doc2);
        await dbContext.SaveChangesAsync();

        return (doc1.ReferenceId.Value, doc1No, doc1WorkflowId, doc2.ReferenceId.Value);
    }

    private async Task ExerciseRuntimeBridgeAsync(string workflowInstanceId, string adminUserId)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        SetRootTenant(scope);

        IApprovalRuntimeBridge bridge = scope.ServiceProvider.GetRequiredService<IApprovalRuntimeBridge>();

        ApprovalExecutionContextDto? ctx = await bridge.GetExecutionContextAsync(workflowInstanceId);
        ctx.ShouldNotBeNull();

        await bridge.SetDocumentStatusAsync(workflowInstanceId, "PendingHR", "HR Review", notifySource: false);

        OpenApprovalStageResult stageResult = await bridge.OpenStageAsync(new OpenApprovalStageRequest(
            WorkflowInstanceId: workflowInstanceId,
            StageName: "HR Approval",
            Instructions: "Verify HR compliance",
            Mode: ApprovalStageMode.Single,
            RequiredCount: 1,
            RequiredPercent: null,
            Approvers: [new ApproverTargetDto(adminUserId, "PER00000001", "Root Admin", "DirectUser")],
            Actions: null,
            ActionMetadataJson: null,
            ShortCircuitActions: null,
            AllowWithdrawal: true,
            DueHours: 24,
            BookmarkId: null));
        stageResult.HasApprovers.ShouldBeTrue();
        stageResult.StageRefId.ShouldNotBeNullOrWhiteSpace();

        await bridge.BindStageActionTriggerAsync(new BindStageActionTriggerRequest(
            WorkflowInstanceId: workflowInstanceId,
            Action: "Approve",
            ActionMetadataJson: null,
            BookmarkId: "bm-hr-approve"));

        (bool foundPayload, object? daysValue) = await bridge.ReadPayloadFieldAsync(
            workflowInstanceId,
            "days",
            PayloadValueType.Int);
        foundPayload.ShouldBeTrue();
        daysValue.ShouldNotBeNull();

        bool escalated = await bridge.EscalateActiveStageAsync(new EscalateStageRequest(
            WorkflowInstanceId: workflowInstanceId,
            FallbackApprovers: [new ApproverTargetDto(adminUserId, "PER00000001", "Root Admin Escalation", "Escalation")],
            Reason: "SLA breached"));
        escalated.ShouldBeTrue();

        await bridge.SendNoticeAsync(
            workflowInstanceId,
            NoticeRecipientKind.Both,
            customTargetUserIds: null,
            title: "Notice",
            message: "Please review");

        await bridge.AppendSystemLogAsync(workflowInstanceId, "AutoCheck", "Verified by integration test");

        IApproverResolverService resolver = scope.ServiceProvider.GetRequiredService<IApproverResolverService>();
        IReadOnlyList<ApproverTargetDto> actorTargets = await resolver.ResolveDocumentActorAsync(
            workflowInstanceId,
            ApprovalSubjectKind.Initiator);
        actorTargets.Count.ShouldBe(1);

        await bridge.CompleteDocumentAsync(new CompleteApprovalDocumentRequest(
            WorkflowInstanceId: workflowInstanceId,
            Outcome: "Approved",
            Comment: "All stages done"));
    }

    private static async Task AssertOkAsync(HttpClient client, string url)
    {
        HttpResponseMessage response = await client.GetAsync(url);
        string body = await response.Content.ReadAsStringAsync();
        response.StatusCode.ShouldBe(HttpStatusCode.OK, $"GET {url} failed with {(int)response.StatusCode}:\n{body}");
    }

    private static void SetRootTenant(IServiceScope scope)
    {
        IMultiTenantContextSetter setter = scope.ServiceProvider.GetRequiredService<IMultiTenantContextSetter>();
        setter.MultiTenantContext = new MultiTenantContext<AppTenantInfo>(new AppTenantInfo
        {
            Id = TestConstants.RootTenantId,
            Identifier = TestConstants.RootTenantId,
            Name = "Root",
        });
    }

    private static string ExtractUserId(string jwtToken)
    {
        var handler = new JwtSecurityTokenHandler();
        JwtSecurityToken jwt = handler.ReadJwtToken(jwtToken);
        string? sub = jwt.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier || c.Type == "sub" || c.Type == "nameid")?.Value;
        sub.ShouldNotBeNullOrWhiteSpace("JWT must contain a user ID claim.");
        return sub;
    }
}
