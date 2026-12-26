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
        services.AddScoped<IPropertyUIHandler, WorkflowStatusOptionsProvider>();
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
    public async Task UserActionEvent_Descriptor_Should_Have_Dropdown_JsonEditor_And_Hidden_EventName()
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
            ("Withdraw", nameof(UserActionType.Withdraw)),
            ("Return", nameof(UserActionType.Return))
        ]);

        var metadataInput = descriptor.Inputs.Single(i => i.Name == nameof(UserActionActivityBase.ActionMetadata));
        metadataInput.UIHint.ShouldBe(InputUIHints.JsonEditor);
        metadataInput.UISpecifications.ShouldNotBeNull();
        metadataInput.UISpecifications.ShouldContainKey(InputUIHints.CodeEditor);
        var codeOptions = metadataInput.UISpecifications[InputUIHints.CodeEditor].ShouldBeOfType<CodeEditorOptions>();
        codeOptions.Language.ShouldBe("json");
    }

    [Fact]
    public async Task UserActionEvent_Should_Serialize_And_Deserialize_Cleanly_For_ElsaStudio_Save()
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

        var customAction = new UserActionEvent
        {
            Id = "custom-action-1",
            Action = new Input<string>("bypass"),
            ActionMetadata = new Input<string?>("{\"icon\":\"arrow-up\"}")
        };

        string customActionJson = serializer.Serialize(customAction);
        var deserializedCustomAction = serializer.Deserialize<UserActionEvent>(customActionJson);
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
        bookmark.Metadata["metadata"].ShouldBe("{\"variant\":\"primary\"}");
    }

    [Fact]
    public async Task UserActionEvent_With_NonBuiltIn_Action_Should_Create_Custom_Bookmark()
    {
        await using var sp = BuildServiceProvider();
        await PopulateRegistryAsync(sp);

        var activity = new UserActionEvent
        {
            Id = "bypass-step",
            Action = new Input<string>("bypass"),
        };

        await using var scope = sp.CreateAsyncScope();
        var runner = scope.ServiceProvider.GetRequiredService<IWorkflowRunner>();
        var result = await runner.RunAsync(activity);

        result.WorkflowState.Status.ShouldBe(WorkflowStatus.Running);
        result.WorkflowState.Bookmarks.Count.ShouldBe(1);

        var bookmark = result.WorkflowState.Bookmarks.Single();
        bookmark.Name.ShouldBe(ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>());
        bookmark.Metadata.ShouldNotBeNull();
        bookmark.Metadata["eventName"].ShouldBe("user-action:custom:bypass");
    }

    [Fact]
    public async Task TriggerUserActionCommandHandler_Should_Send_Stimulus_For_BuiltIn_Action()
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
            action: "Approve",
            payload: new { Comment = "LGTM" });

        var response = await handler.Handle(command, CancellationToken.None);

        response.EventName.ShouldBe("user-action:approve");
        response.Action.ShouldBe("Approve");
        response.Dispatched.ShouldBeTrue();

        await bookmarkStore.Received(1).FindAsync(
            Arg.Is<BookmarkFilter>(f =>
                f.WorkflowInstanceId == "inst-1" &&
                f.Name == ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>() &&
                f.Hash == "hash-approve"),
            Arg.Any<CancellationToken>());

        await stimulusSender.Received(1).SendAsync(
            ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>(),
            Arg.Is<EventStimulus>(s => s.EventName == "user-action:approve"),
            Arg.Is<StimulusMetadata>(m =>
                m.WorkflowInstanceId == "inst-1" &&
                m.Input != null &&
                m.Input.ContainsKey(Event.EventInputWorkflowInputKey)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TriggerUserActionCommandHandler_Should_Send_Custom_Stimulus_To_UserActionEvent()
    {
        var stimulusSender = Substitute.For<IStimulusSender>();
        stimulusSender
            .SendAsync(Arg.Any<string>(), Arg.Any<object>(), Arg.Any<StimulusMetadata>(), Arg.Any<CancellationToken>())
            .Returns(new SendStimulusResult([new RunWorkflowInstanceResponse()]));

        var stimulusHasher = Substitute.For<IStimulusHasher>();
        stimulusHasher
            .Hash(Arg.Any<string>(), Arg.Any<object>(), Arg.Any<string?>())
            .Returns("hash-bypass");

        var bookmarkStore = Substitute.For<IBookmarkStore>();
        bookmarkStore
            .FindAsync(Arg.Any<BookmarkFilter>(), Arg.Any<CancellationToken>())
            .Returns(new StoredBookmark { Id = "bm-2", WorkflowInstanceId = "inst-2", Hash = "hash-bypass" });

        var handler = new TriggerUserActionCommandHandler(
            stimulusSender,
            bookmarkStore,
            stimulusHasher,
            NullLogger<TriggerUserActionCommandHandler>.Instance);

        var command = CreateCommand(
            instanceId: "inst-2",
            action: "bypass");

        var response = await handler.Handle(command, CancellationToken.None);

        response.EventName.ShouldBe("user-action:custom:bypass");
        response.Action.ShouldBe("custom:bypass");
        response.Dispatched.ShouldBeTrue();

        await bookmarkStore.Received(1).FindAsync(
            Arg.Is<BookmarkFilter>(f =>
                f.WorkflowInstanceId == "inst-2" &&
                f.Name == ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>() &&
                f.Hash == "hash-bypass"),
            Arg.Any<CancellationToken>());

        await stimulusSender.Received(1).SendAsync(
            ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>(),
            Arg.Is<EventStimulus>(s => s.EventName == "user-action:custom:bypass"),
            Arg.Is<StimulusMetadata>(m => m.WorkflowInstanceId == "inst-2"),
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
            action: "Approve");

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
    public async Task ListUserActionsQueryHandler_Should_Filter_And_Map_User_Action_Bookmarks()
    {
        string userActionType = ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>();
        var older = DateTimeOffset.UtcNow.AddMinutes(-10);
        var newer = DateTimeOffset.UtcNow.AddMinutes(-2);

        var bookmarkStore = Substitute.For<IBookmarkStore>();
        bookmarkStore
            .FindManyAsync(Arg.Any<BookmarkFilter>(), Arg.Any<CancellationToken>())
            .Returns(
            [
                new StoredBookmark
                {
                    Id = "bm-custom",
                    WorkflowInstanceId = "inst-1",
                    CorrelationId = "corr-1",
                    ActivityInstanceId = "act-2",
                    Name = userActionType,
                    Payload = new EventStimulus("user-action:custom:bypass"),
                    Metadata = new Dictionary<string, string> { ["metadata"] = "{\"color\":\"orange\"}" },
                    CreatedAt = newer
                },
                new StoredBookmark
                {
                    Id = "bm-builtin",
                    WorkflowInstanceId = "inst-1",
                    CorrelationId = "corr-1",
                    ActivityInstanceId = "act-1",
                    Name = userActionType,
                    Metadata = new Dictionary<string, string> { ["eventName"] = "user-action:approve" },
                    CreatedAt = older
                }
            ]);

        var handler = new ListUserActionsQueryHandler(bookmarkStore);
        var query = new ListUserActionsQuery(InstanceId: "inst-1");

        var results = await handler.Handle(query, CancellationToken.None);

        await bookmarkStore.Received(1).FindManyAsync(
            Arg.Is<BookmarkFilter>(f =>
                f.WorkflowInstanceId == "inst-1" &&
                f.Name == userActionType),
            Arg.Any<CancellationToken>());

        results.Count.ShouldBe(2);
        results[0].EventName.ShouldBe("user-action:approve");
        results[0].Action.ShouldBe("approve");
        results[0].Metadata.ShouldBeNull();

        results[1].EventName.ShouldBe("user-action:custom:bypass");
        results[1].Action.ShouldBe("custom:bypass");
        results[1].Metadata.ShouldNotBeNull();
        results[1].Metadata!["color"]!.ToString().ShouldBe("orange");
    }

    [Fact]
    public void ListUserActionsQueryValidator_Should_Validate_InstanceId()
    {
        var validator = new ListUserActionsQueryValidator();

        validator.Validate(new ListUserActionsQuery(InstanceId: "")).IsValid.ShouldBeFalse();
        validator.Validate(new ListUserActionsQuery(InstanceId: "   ")).IsValid.ShouldBeFalse();
        validator.Validate(new ListUserActionsQuery(InstanceId: "inst-1")).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void TriggerUserActionCommandValidator_Should_Validate_Required_And_Optional_Fields()
    {
        var validator = new TriggerUserActionCommandValidator();

        validator.Validate(CreateCommand(instanceId: "")).IsValid.ShouldBeFalse();
        validator.Validate(CreateCommand(instanceId: "inst-1", action: "")).IsValid.ShouldBeFalse();
        validator.Validate(CreateCommand(instanceId: "inst-1", action: "user-action:")).IsValid.ShouldBeFalse();
        validator.Validate(CreateCommand(instanceId: "inst-1", action: "user-action:custom:")).IsValid.ShouldBeFalse();
        validator.Validate(CreateCommand(instanceId: "inst-1", action: "custom:")).IsValid.ShouldBeFalse();

        validator.Validate(CreateCommand(instanceId: "inst-1", action: "Approve")).IsValid.ShouldBeTrue();
        validator.Validate(CreateCommand(instanceId: "inst-1", action: "Withdraw")).IsValid.ShouldBeTrue();
        validator.Validate(CreateCommand(instanceId: "inst-1", action: "bypass")).IsValid.ShouldBeTrue();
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
    public async Task TriggerIndexer_Should_Extract_Formatted_EventStimulus_For_BuiltIn_And_Custom_Actions()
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
                        Action = new Input<string>(nameof(UserActionType.Withdraw))
                    },
                    new UserActionEvent
                    {
                        Id = "act-2",
                        CanStartWorkflow = true,
                        Action = new Input<string>("bypass")
                    }
                ]
            }
        };

        await using var scope = sp.CreateAsyncScope();
        var triggerIndexer = scope.ServiceProvider.GetRequiredService<ITriggerIndexer>();
        var stimulusHasher = scope.ServiceProvider.GetRequiredService<IStimulusHasher>();
        var triggers = (await triggerIndexer.GetTriggersAsync(workflow, CancellationToken.None)).ToList();

        string expectedBuiltInHash = stimulusHasher.Hash(
            ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>(),
            new EventStimulus("user-action:withdraw"));
        string expectedCustomHash = stimulusHasher.Hash(
            ActivityTypeNameHelper.GenerateTypeName<UserActionEvent>(),
            new EventStimulus("user-action:custom:bypass"));

        triggers.Count.ShouldBe(2);
        triggers.Select(t => t.Hash).ShouldBe(
        [
            expectedBuiltInHash,
            expectedCustomHash
        ], ignoreOrder: true);
        triggers.Select(t => ((EventStimulus)t.Payload!).EventName).ShouldBe(
        [
            "user-action:withdraw",
            "user-action:custom:bypass"
        ], ignoreOrder: true);
    }

    [Theory]
    [InlineData("\"Approve\"", "Approve")]
    [InlineData("\"Withdraw\"", "Withdraw")]
    [InlineData("\"user-action:approve\"", "user-action:approve")]
    [InlineData("\"bypass\"", "bypass")]
    [InlineData("\"user-action:custom:bypass\"", "user-action:custom:bypass")]
    public void TriggerUserActionRequest_Should_Deserialize_Action_Strings(
        string actionJson,
        string expectedAction)
    {
        string json = $$"""
            {
              "instanceId": "811bf240d043c92b",
              "action": {{actionJson}}
            }
            """;

        var request = System.Text.Json.JsonSerializer.Deserialize<TriggerUserActionRequest>(
            json,
            System.Text.Json.JsonSerializerOptions.Web);

        request.ShouldNotBeNull();
        request.Action.ShouldBe(expectedAction);
    }

    private static TriggerUserActionCommand CreateCommand(
        string instanceId,
        string action = "Submit",
        object? payload = null,
        Dictionary<string, object?>? metadata = null) =>
        new(instanceId, action, payload, metadata);
}
