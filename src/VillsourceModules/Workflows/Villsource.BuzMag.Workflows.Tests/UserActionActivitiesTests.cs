using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Activities;
using Elsa.Workflows.Helpers;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Extensions;
using Elsa.Workflows.Models;
using Elsa.Workflows.Runtime;
using Elsa.Workflows.Runtime.Activities;
using Elsa.Workflows.Runtime.Entities;
using Elsa.Workflows.Runtime.Filters;
using Elsa.Workflows.Runtime.Messages;
using Elsa.Workflows.Runtime.Options;
using Elsa.Workflows.Runtime.Results;
using Elsa.Workflows.Runtime.Stimuli;
using Elsa.Workflows.UIHints;
using Elsa.Workflows.UIHints.CodeEditor;
using Elsa.Workflows.UIHints.Dropdown;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Villsource.BuzMag.Workflows.Activities;
using Villsource.BuzMag.Workflows.Activities.OptionsProviders;
using Villsource.BuzMag.Workflows.Constants;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;
using Villsource.BuzMag.Workflows.Features.v1.UserActions;
using Villsource.BuzMag.Workflows.Modifiers;
using Xunit;

namespace Villsource.BuzMag.Workflows.Tests;

public sealed class UserActionActivitiesTests
{
    private static ServiceProvider BuildServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddElsa(elsa =>
        {
            elsa.UseWorkflowManagement();
            elsa.UseWorkflowRuntime();
        });

        // Mirror WorkflowsModule.ConfigureServices registration order (runs after AddElsa).
        services.AddSingleton<IActivityDescriptorModifier, UserActionEventDescriptorModifier>();
        services.AddScoped<IPropertyUIHandler, UserActionTypeOptionsProvider>();
        services.AddScoped<IPropertyUIHandler, JsonMetadataCodeEditorOptionsProvider>();
        services.AddActivitiesFrom<WorkflowsModule>();

        return services.BuildServiceProvider();
    }

    private static async Task<IActivityRegistry> PopulateRegistryAsync(IServiceProvider sp)
    {
        var populator = sp.GetRequiredService<IActivityRegistryPopulator>();
        await populator.PopulateRegistryAsync();
        return sp.GetRequiredService<IActivityRegistry>();
    }

    [Fact]
    public async Task UserActionEvent_Descriptor_Should_Have_Dropdown_CodeEditor_And_Hidden_EventName()
    {
        await using var sp = BuildServiceProvider();
        var registry = await PopulateRegistryAsync(sp);

        var descriptor = registry.Find(d => d.ClrType == typeof(UserActionEvent));
        descriptor.ShouldNotBeNull();
        descriptor.Category.ShouldBe(WorkflowActivityConstants.Category);
        descriptor.DisplayName.ShouldBe("User Action");
        descriptor.Kind.ShouldBe(ActivityKind.Trigger);

        var eventNameInput = descriptor.Inputs.Single(i => i.Name == nameof(Event.EventName));
        eventNameInput.IsBrowsable.ShouldBe(false);
        eventNameInput.IsReadOnly.ShouldBe(true);

        var actionInput = descriptor.Inputs.Single(i => i.Name == nameof(UserActionEvent.Action));
        actionInput.UIHint.ShouldBe(InputUIHints.DropDown);
        actionInput.DefaultValue.ShouldBe(nameof(UserActionType.Submit));
        actionInput.UISpecifications.ShouldNotBeNull();
        actionInput.UISpecifications.ShouldContainKey(InputUIHints.DropDown);

        var dropDownProps = actionInput.UISpecifications[InputUIHints.DropDown].ShouldBeOfType<DropDownProps>();
        dropDownProps.SelectList.ShouldNotBeNull();
        dropDownProps.SelectList.Items.Select(i => (i.Text, i.Value)).ShouldBe(
        [
            ("Submit", nameof(UserActionType.Submit)),
            ("Approve", nameof(UserActionType.Approve)),
            ("Reject", nameof(UserActionType.Reject)),
            ("Withdrawn", nameof(UserActionType.Withdrawn)),
            ("Return", nameof(UserActionType.Return))
        ]);

        var metadataInput = descriptor.Inputs.Single(i => i.Name == nameof(UserActionActivityBase.ActionMetadata));
        metadataInput.UIHint.ShouldBe(InputUIHints.CodeEditor);
        metadataInput.UISpecifications.ShouldNotBeNull();
        metadataInput.UISpecifications.ShouldContainKey(InputUIHints.CodeEditor);
        var codeOptions = metadataInput.UISpecifications[InputUIHints.CodeEditor].ShouldBeOfType<CodeEditorOptions>();
        codeOptions.Language.ShouldBe("json");
    }

    [Fact]
    public async Task CustomUserActionEvent_Descriptor_Should_Have_ActionName_CodeEditor_And_Hidden_EventName()
    {
        await using var sp = BuildServiceProvider();
        var registry = await PopulateRegistryAsync(sp);

        var descriptor = registry.Find(d => d.ClrType == typeof(CustomUserActionEvent));
        descriptor.ShouldNotBeNull();
        descriptor.Category.ShouldBe(WorkflowActivityConstants.Category);
        descriptor.DisplayName.ShouldBe("Custom User Action");
        descriptor.Kind.ShouldBe(ActivityKind.Trigger);

        var eventNameInput = descriptor.Inputs.Single(i => i.Name == nameof(Event.EventName));
        eventNameInput.IsBrowsable.ShouldBe(false);
        eventNameInput.IsReadOnly.ShouldBe(true);

        var actionNameInput = descriptor.Inputs.Single(i => i.Name == nameof(CustomUserActionEvent.ActionName));
        actionNameInput.UIHint.ShouldBe(InputUIHints.SingleLine);
        actionNameInput.DefaultValue.ShouldBe("custom");

        var metadataInput = descriptor.Inputs.Single(i => i.Name == nameof(UserActionActivityBase.ActionMetadata));
        metadataInput.UIHint.ShouldBe(InputUIHints.CodeEditor);
        metadataInput.UISpecifications.ShouldNotBeNull();
        metadataInput.UISpecifications.ShouldContainKey(InputUIHints.CodeEditor);
    }

    [Fact]
    public async Task Activities_Should_Serialize_And_Deserialize_Cleanly_For_ElsaStudio_Save()
    {
        await using var sp = BuildServiceProvider();
        await PopulateRegistryAsync(sp);

        var serializer = sp.GetRequiredService<IActivitySerializer>();

        var userAction = new UserActionEvent
        {
            Id = "user-action-1",
            Action = new Input<string>(nameof(UserActionType.Approve)),
            ActionMetadata = new Input<string?>("{\"color\":\"green\"}")
        };

        string userActionJson = serializer.Serialize(userAction);
        var deserializedUserAction = serializer.Deserialize<UserActionEvent>(userActionJson);
        deserializedUserAction.ShouldNotBeNull();
        deserializedUserAction.Id.ShouldBe("user-action-1");

        var customAction = new CustomUserActionEvent
        {
            Id = "custom-action-1",
            ActionName = new Input<string>("escalate"),
            ActionMetadata = new Input<string?>("{\"icon\":\"arrow-up\"}")
        };

        string customActionJson = serializer.Serialize(customAction);
        var deserializedCustomAction = serializer.Deserialize<CustomUserActionEvent>(customActionJson);
        deserializedCustomAction.ShouldNotBeNull();
        deserializedCustomAction.Id.ShouldBe("custom-action-1");
    }

    [Fact]
    public async Task UserActionEvent_Should_Create_Bookmark_With_Formatted_EventName_And_UI_Metadata()
    {
        await using var sp = BuildServiceProvider();
        await PopulateRegistryAsync(sp);

        var activity = new UserActionEvent
        {
            Id = "approve-step",
            Action = new Input<string>(nameof(UserActionType.Approve)),
            ActionMetadata = new Input<string?>("{\"variant\":\"primary\"}")
        };

        await using var scope = sp.CreateAsyncScope();
        var runner = scope.ServiceProvider.GetRequiredService<IWorkflowRunner>();
        var result = await runner.RunAsync(activity);

        result.WorkflowState.Status.ShouldBe(WorkflowStatus.Running);
        result.WorkflowState.Bookmarks.Count.ShouldBe(1);

        var bookmark = result.WorkflowState.Bookmarks.Single();
        bookmark.Name.ShouldBe(ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>());
        bookmark.Metadata.ShouldNotBeNull();
        bookmark.Metadata["eventName"].ShouldBe("user-action:approve");
        bookmark.Metadata["displayLabel"].ShouldBe("Approve");
        bookmark.Metadata["description"].ShouldBe("Approve request");
        bookmark.Metadata["metadata"].ShouldBe("{\"variant\":\"primary\"}");
    }

    [Fact]
    public async Task CustomUserActionEvent_Should_Create_Bookmark_With_Formatted_EventName()
    {
        await using var sp = BuildServiceProvider();
        await PopulateRegistryAsync(sp);

        var activity = new CustomUserActionEvent
        {
            Id = "escalate-step",
            ActionName = new Input<string>("Escalate_To_VP"),
        };

        await using var scope = sp.CreateAsyncScope();
        var runner = scope.ServiceProvider.GetRequiredService<IWorkflowRunner>();
        var result = await runner.RunAsync(activity);

        result.WorkflowState.Status.ShouldBe(WorkflowStatus.Running);
        result.WorkflowState.Bookmarks.Count.ShouldBe(1);

        var bookmark = result.WorkflowState.Bookmarks.Single();
        bookmark.Name.ShouldBe(ActivityTypeNameHelper.GenerateTypeName<CustomUserActionEvent>());
        bookmark.Metadata.ShouldNotBeNull();
        bookmark.Metadata["eventName"].ShouldBe("user-action:escalate_to_vp");
        bookmark.Metadata["displayLabel"].ShouldBe("Escalate to VP");
    }

    [Fact]
    public async Task TriggerUserActionCommandHandler_Should_Send_Stimulus_To_UserActionEvent()
    {
        var stimulusSender = Substitute.For<IStimulusSender>();
        stimulusSender
            .SendAsync(Arg.Any<string>(), Arg.Any<object>(), Arg.Any<StimulusMetadata>(), Arg.Any<CancellationToken>())
            .Returns(new SendStimulusResult([new RunWorkflowInstanceResponse()]));

        var stimulusHasher = Substitute.For<IStimulusHasher>();
        stimulusHasher
            .Hash(Arg.Any<string>(), Arg.Any<object>(), Arg.Any<string?>())
            .Returns("hash-approve");

        var bookmarkStore = Substitute.For<IBookmarkStore>();
        bookmarkStore
            .FindAsync(Arg.Any<BookmarkFilter>(), Arg.Any<CancellationToken>())
            .Returns(new StoredBookmark { Id = "bm-1", WorkflowInstanceId = "inst-1", Hash = "hash-approve" });

        var handler = new TriggerUserActionCommandHandler(
            stimulusSender,
            bookmarkStore,
            stimulusHasher,
            NullLogger<TriggerUserActionCommandHandler>.Instance);

        var command = CreateCommand(
            instanceId: "inst-1",
            correlationId: "corr-1",
            activityId: "act-1",
            action: UserActionType.Approve,
            payload: new { Comment = "LGTM" });

        var response = await handler.Handle(command, CancellationToken.None);

        response.EventName.ShouldBe("user-action:approve");
        response.Action.ShouldBe("Approve");
        response.Dispatched.ShouldBeTrue();

        await bookmarkStore.Received(1).FindAsync(
            Arg.Is<BookmarkFilter>(f =>
                f.WorkflowInstanceId == "inst-1" &&
                f.CorrelationId == "corr-1" &&
                f.ActivityInstanceId == "act-1" &&
                f.Name == ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>() &&
                f.Hash == "hash-approve"),
            Arg.Any<CancellationToken>());

        await stimulusSender.Received(1).SendAsync(
            ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>(),
            Arg.Is<EventStimulus>(s => s.EventName == "user-action:approve"),
            Arg.Is<StimulusMetadata>(m =>
                m.WorkflowInstanceId == "inst-1" &&
                m.CorrelationId == "corr-1" &&
                m.ActivityInstanceId == "act-1" &&
                m.Input != null &&
                m.Input.ContainsKey(Event.EventInputWorkflowInputKey)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TriggerUserActionCommandHandler_Should_Send_Stimulus_To_CustomUserActionEvent()
    {
        var stimulusSender = Substitute.For<IStimulusSender>();
        stimulusSender
            .SendAsync(Arg.Any<string>(), Arg.Any<object>(), Arg.Any<StimulusMetadata>(), Arg.Any<CancellationToken>())
            .Returns(new SendStimulusResult([new RunWorkflowInstanceResponse()]));

        var stimulusHasher = Substitute.For<IStimulusHasher>();
        stimulusHasher
            .Hash(Arg.Any<string>(), Arg.Any<object>(), Arg.Any<string?>())
            .Returns("hash-escalate");

        var bookmarkStore = Substitute.For<IBookmarkStore>();
        bookmarkStore
            .FindAsync(Arg.Any<BookmarkFilter>(), Arg.Any<CancellationToken>())
            .Returns(new StoredBookmark { Id = "bm-2", WorkflowInstanceId = "inst-2", Hash = "hash-escalate" });

        var handler = new TriggerUserActionCommandHandler(
            stimulusSender,
            bookmarkStore,
            stimulusHasher,
            NullLogger<TriggerUserActionCommandHandler>.Instance);

        var command = CreateCommand(
            instanceId: "inst-2",
            correlationId: "corr-2",
            action: UserActionType.Custom,
            customActionName: "Escalate");

        var response = await handler.Handle(command, CancellationToken.None);

        response.EventName.ShouldBe("user-action:escalate");
        response.Action.ShouldBe("Escalate");
        response.Dispatched.ShouldBeTrue();

        await bookmarkStore.Received(1).FindAsync(
            Arg.Is<BookmarkFilter>(f =>
                f.WorkflowInstanceId == "inst-2" &&
                f.CorrelationId == "corr-2" &&
                f.ActivityInstanceId == null &&
                f.Name == ActivityTypeNameHelper.GenerateTypeName<CustomUserActionEvent>() &&
                f.Hash == "hash-escalate"),
            Arg.Any<CancellationToken>());

        await stimulusSender.Received(1).SendAsync(
            ActivityTypeNameHelper.GenerateTypeName<CustomUserActionEvent>(),
            Arg.Is<EventStimulus>(s => s.EventName == "user-action:escalate"),
            Arg.Is<StimulusMetadata>(m =>
                m.WorkflowInstanceId == "inst-2" &&
                m.CorrelationId == "corr-2" &&
                m.ActivityInstanceId == null),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TriggerUserActionCommandHandler_Should_Not_Dispatch_When_Bookmark_Not_Found()
    {
        var stimulusSender = Substitute.For<IStimulusSender>();
        var stimulusHasher = Substitute.For<IStimulusHasher>();
        stimulusHasher
            .Hash(Arg.Any<string>(), Arg.Any<object>(), Arg.Any<string?>())
            .Returns("hash-approve");

        var bookmarkStore = Substitute.For<IBookmarkStore>();
        bookmarkStore
            .FindAsync(Arg.Any<BookmarkFilter>(), Arg.Any<CancellationToken>())
            .Returns((StoredBookmark?)null);

        var handler = new TriggerUserActionCommandHandler(
            stimulusSender,
            bookmarkStore,
            stimulusHasher,
            NullLogger<TriggerUserActionCommandHandler>.Instance);

        var command = CreateCommand(
            instanceId: "inst-missing",
            correlationId: "corr-missing",
            activityId: "act-1",
            action: UserActionType.Approve);

        var response = await handler.Handle(command, CancellationToken.None);

        response.EventName.ShouldBe("user-action:approve");
        response.Action.ShouldBe("Approve");
        response.Dispatched.ShouldBeFalse();

        await stimulusSender.DidNotReceive().SendAsync(
            Arg.Any<string>(),
            Arg.Any<object>(),
            Arg.Any<StimulusMetadata>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void TriggerUserActionCommandValidator_Should_Validate_Required_And_Optional_Fields()
    {
        var validator = new TriggerUserActionCommandValidator();

        validator.Validate(CreateCommand(instanceId: "", correlationId: "corr-1")).IsValid.ShouldBeFalse();
        validator.Validate(CreateCommand(instanceId: "inst-1", correlationId: "")).IsValid.ShouldBeFalse();
        validator.Validate(CreateCommand(instanceId: "inst-1", correlationId: "corr-1", activityId: "   ")).IsValid.ShouldBeFalse();
        validator.Validate(CreateCommand(instanceId: "inst-1", correlationId: "corr-1", action: UserActionType.Custom)).IsValid.ShouldBeFalse();

        validator.Validate(CreateCommand(instanceId: "inst-1", correlationId: "corr-1")).IsValid.ShouldBeTrue();
        validator.Validate(CreateCommand(instanceId: "inst-1", correlationId: "corr-1", activityId: "act-1")).IsValid.ShouldBeTrue();
        validator.Validate(CreateCommand(instanceId: "inst-1", correlationId: "corr-1", action: UserActionType.Custom, customActionName: "escalate")).IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task UserActionEvent_Should_Resume_And_Complete_With_Payload_Via_Real_WorkflowRunner()
    {
        await using var sp = BuildServiceProvider();
        await PopulateRegistryAsync(sp);

        var activity = new UserActionEvent
        {
            Id = "approve-step",
            Action = new Input<string>(nameof(UserActionType.Approve)),
        };

        await using var scope = sp.CreateAsyncScope();
        var graphBuilder = scope.ServiceProvider.GetRequiredService<IWorkflowGraphBuilder>();
        var workflowGraph = await graphBuilder.BuildAsync(Workflow.FromActivity(activity));
        var runner = scope.ServiceProvider.GetRequiredService<IWorkflowRunner>();

        var firstRun = await runner.RunAsync(workflowGraph);
        firstRun.WorkflowState.Status.ShouldBe(WorkflowStatus.Running);
        var bookmark = firstRun.WorkflowState.Bookmarks.Single();

        var expectedPayload = new { ApprovedBy = "manager-1", Comment = "Approved" };
        var resumeOptions = new global::Elsa.Workflows.Options.RunWorkflowOptions
        {
            BookmarkId = bookmark.Id,
            Input = new Dictionary<string, object>
            {
                [Event.EventInputWorkflowInputKey] = expectedPayload
            }
        };

        var resumed = await runner.RunAsync(workflowGraph, firstRun.WorkflowState, resumeOptions);
        resumed.WorkflowState.Status.ShouldBe(WorkflowStatus.Finished);

        var outputRegister = resumed.WorkflowExecutionContext.GetActivityOutputRegister();
        var result = outputRegister.FindOutputByActivityId(activity.Id, "Result");
        result.ShouldBe(expectedPayload);
    }

    [Fact]
    public async Task TriggerIndexer_Should_Extract_Formatted_EventStimulus_For_Both_Activities()
    {
        await using var sp = BuildServiceProvider();
        await PopulateRegistryAsync(sp);

        var workflow = new Workflow
        {
            Identity = new WorkflowIdentity("wf-def-1", 1, "wf-def-v1"),
            Root = new Sequence
            {
                Activities =
                [
                    new UserActionEvent
                    {
                        Id = "act-1",
                        CanStartWorkflow = true,
                        Action = new Input<string>(nameof(UserActionType.Reject))
                    },
                    new CustomUserActionEvent
                    {
                        Id = "act-2",
                        CanStartWorkflow = true,
                        ActionName = new Input<string>("RequestInfo")
                    }
                ]
            }
        };

        await using var scope = sp.CreateAsyncScope();
        var triggerIndexer = scope.ServiceProvider.GetRequiredService<ITriggerIndexer>();
        var stimulusHasher = scope.ServiceProvider.GetRequiredService<IStimulusHasher>();
        var triggers = (await triggerIndexer.GetTriggersAsync(workflow, CancellationToken.None)).ToList();

        string expectedUserActionHash = stimulusHasher.Hash(
            ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>(),
            new EventStimulus("user-action:reject"));
        string expectedCustomActionHash = stimulusHasher.Hash(
            ActivityTypeNameHelper.GenerateTypeName<CustomUserActionEvent>(),
            new EventStimulus("user-action:requestinfo"));

        triggers.Count.ShouldBe(2);
        triggers.Select(t => t.Hash).ShouldBe(
        [
            expectedUserActionHash,
            expectedCustomActionHash
        ], ignoreOrder: true);
        triggers.Select(t => ((EventStimulus)t.Payload!).EventName).ShouldBe(
        [
            "user-action:reject",
            "user-action:requestinfo"
        ], ignoreOrder: true);
    }

    [Theory]
    [InlineData("\"Approve\"", UserActionType.Approve)]
    [InlineData("\"approve\"", UserActionType.Approve)]
    [InlineData("\"user-action:approve\"", UserActionType.Approve)]
    [InlineData("\"user-action:REJECT\"", UserActionType.Reject)]
    [InlineData("1", UserActionType.Approve)]
    public void TriggerUserActionRequest_Should_Deserialize_Valid_Action_Formats(
        string actionJson,
        UserActionType expectedAction)
    {
        string json = $$"""
            {
              "instanceId": "811bf240d043c92b",
              "correlationId": "a",
              "activityId": "8a5cd312516de6ax",
              "action": {{actionJson}}
            }
            """;

        var request = System.Text.Json.JsonSerializer.Deserialize<TriggerUserActionRequest>(
            json,
            System.Text.Json.JsonSerializerOptions.Web);

        request.ShouldNotBeNull();
        request.Action.ShouldBe(expectedAction);
    }

    [Theory]
    [InlineData("\"invalid\"")]
    [InlineData("\"user-action:\"")]
    [InlineData("999")]
    public void TriggerUserActionRequest_Should_Reject_Invalid_Action_Formats(string actionJson)
    {
        string json = $$"""
            {
              "instanceId": "811bf240d043c92b",
              "correlationId": "a",
              "action": {{actionJson}}
            }
            """;

        Should.Throw<System.Text.Json.JsonException>(() =>
            System.Text.Json.JsonSerializer.Deserialize<TriggerUserActionRequest>(
                json,
                System.Text.Json.JsonSerializerOptions.Web));
    }

    private static TriggerUserActionCommand CreateCommand(
        string instanceId,
        string correlationId,
        string? activityId = null,
        UserActionType action = UserActionType.Submit,
        string? customActionName = null,
        object? payload = null,
        Dictionary<string, object?>? metadata = null) =>
        new(instanceId, correlationId, activityId, action, customActionName, payload, metadata);
}
