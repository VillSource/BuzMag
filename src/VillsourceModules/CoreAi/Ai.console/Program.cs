using System.ClientModel;
using Ai.console;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using OpenAI;
using System.ClientModel.Primitives;
#pragma warning disable CA2000


Console.Write("Enter Deepseek API Key: ");
var apiKey = Console.ReadLine()
    ?? throw new ArgumentException("Invalid API Key");

var httpClient = new HttpClient(new DeepSeekReasoningHandler())
{
    Timeout = TimeSpan.FromMinutes(3)
};

var openAiClient = new OpenAIClient(
    credential: new ApiKeyCredential(apiKey),
    options: new OpenAIClientOptions
    {
        Endpoint = new Uri($"https://api.deepseek.com"),
        Transport = new HttpClientPipelineTransport(httpClient)
    }
);


var builder = Kernel.CreateBuilder();
builder.Services.AddSingleton<IFunctionInvocationFilter, ConsoleToolTraceFilter>();
builder.AddOpenAIChatCompletion(
    modelId: "deepseek-flash",
    openAIClient: openAiClient
);

var kernel = builder.Build();

var elsaPlugin = new ElsaWorkflowBuilderPlugin();
kernel.Plugins.AddFromObject(elsaPlugin, "ElsaWorkflowBuilder");

var chat = kernel.GetRequiredService<IChatCompletionService>();
var history = new ChatHistory();

history.AddSystemMessage("""
    You are an Elsa Workflows 3 Flowchart builder for an ERP system. Follow these steps strictly:
    1. Call `get_elsa_catalog_and_js_types` first to get valid typeNames, inputs, outputs, and JS DTO fields.
    2. Call `initialize_workflow`, then add required inputs, outputs, and variables.
    3. Call `add_activity` from `Elsa.Start` to `Elsa.End`:
       - Workflow input ref: expression type="JavaScript", e.g. "getInput('PositionRef')"
       - Variable ref: expression type="JavaScript", e.g. "variables.Manager.Title"
       - Output binding: map `memoryReference.id` to `var-xxxx` from `add_workflow_variable`
    4. Call `connect_activities` for all paths (including True/False or FlowFork branches).
    5. Call `validate_workflow`. Fix any VALIDATION_FAILED errors until VALIDATION_PASSED.
    Respond concisely in plain ASCII/English.
    """);

history.AddUserMessage(
    "Build a workflow accepting PositionRef (String), Amount (Decimal), and Currency (String). " +
    "Resolve approver via ResolveManagerByApprovalLimit. " +
    "If IsFound is true, SetOutput 'Approver' to EffectiveApproverPosition.Title. " +
    "Otherwise, fallback to ResolveOuManagerFromPosition, SetOutput 'Approver' to ManagerPosition.Title, then End."
);

var settings = new OpenAIPromptExecutionSettings
{
    FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(),
    Temperature = 0.1
};

var reply = await chat.GetChatMessageContentAsync(history, settings, kernel);

Console.WriteLine(reply.Content);
Console.WriteLine("\n=== ELSA WORKFLOW JSON ===");
Console.WriteLine(elsaPlugin.Builder.ToJson());

httpClient.Dispose();
