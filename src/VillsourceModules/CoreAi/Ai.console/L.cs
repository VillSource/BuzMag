using Microsoft.SemanticKernel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
// ReSharper disable UnusedMember.Global

namespace Ai.console;

#region Elsa 3 Flowchart Models
#pragma warning disable CA1515
#pragma warning disable CA2227
#pragma warning disable CA1002
#pragma warning disable CA1869
public sealed class ElsaWorkflowDefinition
{
    [JsonPropertyName("$schema")]
    public string Schema { get; set; } = "https://elsaworkflows.io/schemas/workflow-definition/v3.0.0/schema.json";

    [JsonPropertyName("id")]
    public string Id { get; set; } = GenerateHexId(16);

    [JsonPropertyName("definitionId")]
    public string DefinitionId { get; set; } = $"wf-{GenerateHexId(8)}";

    [JsonPropertyName("tenantId")]
    public string? TenantId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "Untitled Workflow";

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    [JsonPropertyName("version")]
    public int Version { get; set; } = 1;

    [JsonPropertyName("toolVersion")]
    public string ToolVersion { get; set; } = "3.0.0";

    [JsonPropertyName("variables")]

    public List<ElsaVariable> Variables { get; set; } = [];

    [JsonPropertyName("inputs")]
    public List<ElsaInputDefinition> Inputs { get; set; } = [];

    [JsonPropertyName("outputs")]
    public List<ElsaOutputDefinition> Outputs { get; set; } = [];

    [JsonPropertyName("outcomes")]
    public List<string> Outcomes { get; set; } = [];

    [JsonPropertyName("customProperties")]
    public Dictionary<string, object?> CustomProperties { get; set; } = [];

    [JsonPropertyName("isReadonly")]
    public bool IsReadonly { get; set; }

    [JsonPropertyName("isSystem")]
    public bool IsSystem { get; set; }

    [JsonPropertyName("isLatest")]
    public bool IsLatest { get; set; } = true;

    [JsonPropertyName("isPublished")]
    public bool IsPublished { get; set; }

    [JsonPropertyName("options")]
    public ElsaWorkflowOptions Options { get; set; } = new();

    [JsonPropertyName("root")]
    public ElsaFlowchartRoot Root { get; set; } = new();

    internal static string GenerateHexId(int length) =>
        Guid.NewGuid().ToString("N")[..length];
}

public sealed class ElsaVariable
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = $"var-{ElsaWorkflowDefinition.GenerateHexId(8)}";

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("typeName")]
    public string TypeName { get; set; } = "Object";

    [JsonPropertyName("isArray")]
    public bool IsArray { get; set; }

    [JsonPropertyName("value")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public object? Value { get; set; }

    [JsonPropertyName("storageDriverTypeName")]
    public string StorageDriverTypeName { get; set; } = "WorkflowInstanceStorageDriver";
}

public sealed class ElsaInputDefinition
{
    [JsonPropertyName("storageDriverType")]
    public string StorageDriverType { get; set; } = "WorkflowInstanceStorageDriver";

    [JsonPropertyName("type")]
    public string Type { get; set; } = "String";

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("displayName")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; set; } = "Primitives";
}

public sealed class ElsaOutputDefinition
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "Object";

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("displayName")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; set; } = "Primitives";
}

public sealed class ElsaWorkflowOptions
{
    [JsonPropertyName("activationStrategyType")]
    public string ActivationStrategyType { get; set; } = "AllowAlwaysStrategy";

    [JsonPropertyName("usableAsActivity")]
    public bool UsableAsActivity { get; set; }

    [JsonPropertyName("autoUpdateConsumingWorkflows")]
    public bool AutoUpdateConsumingWorkflows { get; set; }

    [JsonPropertyName("incidentStrategyType")]
    public string IncidentStrategyType { get; set; } = "FaultStrategy";
}

public sealed class ElsaFlowchartRoot
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "flowchart";

    [JsonPropertyName("nodeId")]
    public string NodeId { get; set; } = "Workflow1:flowchart";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "Flowchart1";

    [JsonPropertyName("type")]
    public string Type { get; set; } = "Elsa.Flowchart";

    [JsonPropertyName("version")]
    public int Version { get; set; } = 1;

    [JsonPropertyName("customProperties")]
    public Dictionary<string, object?> CustomProperties { get; set; } = new()
    {
        ["canStartWorkflow"] = false,
        ["runAsynchronously"] = false,
        ["notFoundConnections"] = Array.Empty<object>()
    };

    [JsonPropertyName("metadata")]
    public Dictionary<string, object?> Metadata { get; set; } = [];

    [JsonPropertyName("activities")]
    public List<ElsaActivityNode> Activities { get; set; } = [];

    [JsonPropertyName("variables")]
    public List<ElsaVariable> Variables { get; set; } = [];

    [JsonPropertyName("connections")]
    public List<ElsaConnection> Connections { get; set; } = [];
}

public sealed class ElsaActivityNode
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = $"act-{ElsaWorkflowDefinition.GenerateHexId(8)}";

    [JsonPropertyName("nodeId")]
    public string NodeId { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("version")]
    public int Version { get; set; } = 1;

    [JsonPropertyName("customProperties")]
    public Dictionary<string, object?> CustomProperties { get; set; } = new()
    {
        ["canStartWorkflow"] = false,
        ["runAsynchronously"] = false
    };

    [JsonPropertyName("metadata")]
    public ElsaActivityMetadata Metadata { get; set; } = new();

    // Dynamic Activity Inputs & Outputs (serialized at top level of activity object in camelCase)
    [JsonExtensionData]
    public Dictionary<string, object?> Properties { get; set; } = [];
}

public sealed class ElsaActivityMetadata
{
    [JsonPropertyName("designer")]
    public ElsaDesignerMetadata Designer { get; set; } = new();

    [JsonPropertyName("displayText")]
    public string DisplayText { get; set; } = string.Empty;
}

public sealed class ElsaDesignerMetadata
{
    [JsonPropertyName("size")]
    public ElsaSize Size { get; set; } = new(264, 162);

    [JsonPropertyName("position")]
    public ElsaPoint Position { get; set; } = new(0, 0);
}

public sealed record ElsaSize(
    [property: JsonPropertyName("width")] double Width,
    [property: JsonPropertyName("height")] double Height);

public sealed record ElsaPoint(
    [property: JsonPropertyName("x")] double X,
    [property: JsonPropertyName("y")] double Y);

public sealed class ElsaInputBinding
{
    [JsonPropertyName("typeName")]
    public string TypeName { get; set; } = "String";

    [JsonPropertyName("expression")]
    public ElsaExpression Expression { get; set; } = new();
}

public sealed class ElsaExpression
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "Literal"; // Literal | JavaScript | Liquid | Object

    [JsonPropertyName("value")]
    public object? Value { get; set; }
}

public sealed class ElsaOutputBinding
{
    [JsonPropertyName("typeName")]
    public string TypeName { get; set; } = "Object";

    [JsonPropertyName("memoryReference")]
    public ElsaMemoryReference MemoryReference { get; set; } = new();
}

public sealed class ElsaMemoryReference
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
}

public sealed class ElsaConnection
{
    [JsonPropertyName("source")]
    public ElsaEndpoint Source { get; set; } = new();

    [JsonPropertyName("target")]
    public ElsaEndpoint Target { get; set; } = new();

    [JsonPropertyName("vertices")]
    public List<ElsaPoint> Vertices { get; set; } = [];
}

public sealed class ElsaEndpoint
{
    [JsonPropertyName("activity")]
    public string Activity { get; set; } = string.Empty;

    [JsonPropertyName("port")]
    public string Port { get; set; } = "Done";
}

#endregion

#region Fluent Builder & Validator

public sealed class ElsaFlowchartBuilder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private int _activityCounter;
    public ElsaWorkflowDefinition Definition { get; private set; } = new();

    public ElsaFlowchartBuilder Reset(string name, string? tenantId = null, string? definitionId = null)
    {
        _activityCounter = 0;
        Definition = new ElsaWorkflowDefinition
        {
            Name = name,
            TenantId = tenantId,
            DefinitionId = string.IsNullOrWhiteSpace(definitionId)
                ? $"wf-{ElsaWorkflowDefinition.GenerateHexId(8)}"
                : definitionId
        };
        return this;
    }

    public ElsaInputDefinition AddInput(string name, string typeName = "String", string? displayName = null, string description = "")
    {
        Definition.Inputs.RemoveAll(i => i.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        var input = new ElsaInputDefinition
        {
            Name = name,
            Type = typeName,
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? name : displayName,
            Description = description
        };
        Definition.Inputs.Add(input);
        return input;
    }

    public ElsaOutputDefinition AddOutput(string name, string typeName = "Object", string? displayName = null, string description = "")
    {
        Definition.Outputs.RemoveAll(o => o.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        var output = new ElsaOutputDefinition
        {
            Name = name,
            Type = typeName,
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? name : displayName,
            Description = description
        };
        Definition.Outputs.Add(output);
        return output;
    }

    public ElsaVariable AddVariable(string name, string typeName, object? defaultValue = null, bool isArray = false)
    {
        var existing = Definition.Variables.FirstOrDefault(v => v.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            existing.TypeName = typeName;
            existing.Value = defaultValue;
            existing.IsArray = isArray;
            return existing;
        }

        var variable = new ElsaVariable
        {
            Name = name,
            TypeName = typeName,
            Value = defaultValue,
            IsArray = isArray
        };
        Definition.Variables.Add(variable);
        return variable;
    }

    public ElsaActivityNode AddActivity(
        string typeName,
        string displayText,
        Dictionary<string, ElsaInputBinding>? inputs = null,
        Dictionary<string, ElsaOutputBinding>? outputs = null,
        bool canStartWorkflow = false)
    {
        ArgumentNullException.ThrowIfNull(typeName);
        _activityCounter++;
#pragma warning disable S6608
        var shortName = typeName.Split('.').Last();
#pragma warning restore S6608
        var actId = $"act-{ElsaWorkflowDefinition.GenerateHexId(8)}";

        var node = new ElsaActivityNode
        {
            Id = actId,
            NodeId = $"Workflow1:flowchart:{actId}",
            Name = $"{shortName}{_activityCounter}",
            Type = typeName,
            CustomProperties = new Dictionary<string, object?>
            {
                ["canStartWorkflow"] = canStartWorkflow || typeName == "Elsa.Start",
                ["runAsynchronously"] = false
            },
            Metadata = new ElsaActivityMetadata
            {
                DisplayText = string.IsNullOrWhiteSpace(displayText) ? shortName : displayText,
                Designer = new ElsaDesignerMetadata
                {
                    Position = new ElsaPoint(60 + ((_activityCounter - 1) * 420), 200),
                    Size = new ElsaSize(264, 162)
                }
            }
        };

        if (inputs is not null)
        {
            foreach (var (key, binding) in inputs)
                node.Properties[ToCamelCase(key)] = binding;
        }

        if (outputs is not null)
        {
            foreach (var (key, binding) in outputs)
                node.Properties[ToCamelCase(key)] = binding;
        }

        Definition.Root.Activities.Add(node);
        return node;
    }

    public ElsaConnection Connect(string sourceActivityId, string targetActivityId, string sourcePort = "Done", string targetPort = "In")
    {
        var conn = new ElsaConnection
        {
            Source = new ElsaEndpoint { Activity = sourceActivityId, Port = sourcePort },
            Target = new ElsaEndpoint { Activity = targetActivityId, Port = targetPort }
        };
        Definition.Root.Connections.Add(conn);
        return conn;
    }

    public List<string> Validate()
    {
        var errors = new List<string>();
        var activities = Definition.Root.Activities;
        var connections = Definition.Root.Connections;

        if (activities.Count == 0)
        {
            errors.Add("Workflow has no activities.");
            return errors;
        }

        var hasStart = activities.Any(a =>
            a.Type == "Elsa.Start" ||
            (a.CustomProperties.TryGetValue("canStartWorkflow", out var canStart) && canStart is true));

        if (!hasStart)
            errors.Add("Workflow must have at least one start activity (e.g., Elsa.Start with canStartWorkflow=true).");

        var hasTerminal = activities.Any(a => a.Type is "Elsa.End" or "Elsa.Finish" or "Elsa.Complete");
        if (!hasTerminal)
            errors.Add("Workflow should have at least one terminal activity (Elsa.End or Elsa.Finish).");

        var activityIds = activities.Select(a => a.Id).ToHashSet();
        var variableIds = Definition.Variables.Select(v => v.Id).ToHashSet();

        foreach (var conn in connections)
        {
            if (!activityIds.Contains(conn.Source.Activity))
                errors.Add($"Connection source activity '{conn.Source.Activity}' does not exist.");
            if (!activityIds.Contains(conn.Target.Activity))
                errors.Add($"Connection target activity '{conn.Target.Activity}' does not exist.");
        }

        foreach (var act in activities)
        {
            foreach (var (propName, propVal) in act.Properties)
            {
                if (propVal is ElsaOutputBinding outBinding && !variableIds.Contains(outBinding.MemoryReference.Id))
                {
                    errors.Add($"Activity '{act.Name}' ({act.Id}) output '{propName}' references unknown variable ID '{outBinding.MemoryReference.Id}'.");
                }
            }

            if (act.Type is "Elsa.FlowDecision" or "Villsource.FSH.Modules.Organization.Workflows.Activities.ChainOfCommand.IsInChainOfCommand")
            {
                var outPorts = connections.Where(c => c.Source.Activity == act.Id).Select(c => c.Source.Port).ToHashSet();
                if (!outPorts.Contains("True") && !outPorts.Contains("False"))
                    errors.Add($"Decision activity '{act.Name}' ({act.Id}) must connect at least 'True' or 'False' port.");
            }
        }

        return errors;
    }

    [RequiresUnreferencedCode("")]
    [RequiresDynamicCode("")]
    public string ToJson() => JsonSerializer.Serialize(Definition, JsonOptions);

    private static string ToCamelCase(string name) =>
        string.IsNullOrEmpty(name) || char.IsLower(name[0])
            ? name
            : char.ToLowerInvariant(name[0]) + name[1..];
}

#endregion

#region Semantic Kernel Plugin (AI Tools)

[SuppressMessage("Design", "CA1024:Use properties where appropriate")]
[SuppressMessage("Minor Code Smell", "S3400:Methods should not return constants")]
[SuppressMessage("Performance", "CA1822:Mark members as static")]
public sealed class ElsaWorkflowBuilderPlugin
{
    public ElsaFlowchartBuilder Builder { get; } = new();

    [KernelFunction("get_elsa_catalog_and_js_types")]
    [Description("ดึงรายการ Activities ทั้งหมดที่รองรับ (Elsa Core + Organization ChainOfCommand) พร้อม Input/Output, Ports และ JavaScript DTO types สำหรับเขียน Expression")]
    public string GetCatalog()
    {
        return """
        === CORE FLOWCHART ACTIVITIES ===
        1. Elsa.Start (isStart=true, ports out: Done)
        2. Elsa.End / Elsa.Finish (isTerminal=true)
        3. Elsa.FlowDecision | inputs: Condition(Boolean) | ports out: True, False
        4. Elsa.FlowFork | inputs: Branches(List<String>, Literal JSON array e.g. "[\"Branch 1\",\"Branch 2\"]") | ports out: <each branch name>
        5. Elsa.FlowJoin | inputs: Mode(FlowJoinMode: WaitAll | WaitAllActive | WaitAny) | ports out: Done
        6. Elsa.SetOutput | inputs: OutputName(String), OutputValue(Object) | ports out: Done
        7. Elsa.RunJavaScript | inputs: Script(String, JavaScript), PossibleOutcomes(List<String>) | outputs: Result(Object)
        8. Elsa.Delay | inputs: TimeSpan(TimeSpan e.g. "00:01:00")
        9. Villsource.Modules.Elsa.Core.Activities.CompareValues | inputs: Left(Object), Operator(String: ==,!=,>,<,>=,<=), Right(Object) | outputs: Result(Boolean)

        === ORGANIZATION CHAIN-OF-COMMAND ACTIVITIES ===
        Namespace prefix: Villsource.FSH.Modules.Organization.Workflows.Activities.ChainOfCommand.
        1. ResolveDirectManager | inputs: PositionRefId(String), ClimbToFirstActive(Boolean), IncludeInactive(Boolean) | outputs: IsFound(Boolean), Result(ChainOfCommandPositionDto)
        2. ResolveEffectiveManager | inputs: PositionRefId(String), DocumentTypeCode(String), FallbackToOuManager(Boolean), ClimbToFirstActive(Boolean) | outputs: EffectiveApproverPosition(ChainOfCommandPositionDto), NominalManagerPosition(ChainOfCommandPositionDto), IsDelegated(Boolean), IsFound(Boolean), Result(EffectiveManagerResolutionDto)
        3. ResolveManagerByApprovalLimit | inputs: PositionRefId(String), RequiredAmount(Decimal), Currency(String), DocumentTypeCode(String), FallbackToOuManager(Boolean) | outputs: EffectiveApproverPosition(ChainOfCommandPositionDto), IsDelegated(Boolean), IsFound(Boolean), Result(EffectiveManagerResolutionDto)
        4. ResolveManagerByMinJobGrade | inputs: PositionRefId(String), MinRankOrder(Int32), MinJobLevelCategory(String: OPERATIONAL|SUPERVISORY|MANAGEMENT|EXECUTIVE), DocumentTypeCode(String), FallbackToOuManager(Boolean) | outputs: EffectiveApproverPosition(ChainOfCommandPositionDto), IsFound(Boolean), Result(EffectiveManagerResolutionDto)
        5. ResolveApprovalChain | inputs: PositionRefId(String), DocumentTypeCode(String), MaxDepth(Int32), FallbackToOuManager(Boolean) | outputs: FirstStep(EffectiveManagerResolutionDto), FirstApproverPosition(ChainOfCommandPositionDto), Count(Int32), Result(List<EffectiveManagerResolutionDto>)
        6. ResolveOuManagerFromPosition | inputs: PositionRefId(String), ExcludeSelf(Boolean), IncludeInactiveOu(Boolean) | outputs: ManagerPosition(ChainOfCommandPositionDto), ResolvedOrgUnitName(String), IsFound(Boolean), Result(OuManagerResolutionDto)
        7. ResolveOuManagerFromOrgUnit | inputs: OrgUnitRefId(String), StartFromParent(Boolean), IncludeInactiveOu(Boolean) | outputs: ManagerPosition(ChainOfCommandPositionDto), IsFound(Boolean), Result(OuManagerResolutionDto)
        8. GetDirectReports | inputs: ManagerPositionRefId(String), IncludeInactive(Boolean) | outputs: FirstPosition(ChainOfCommandPositionDto), Count(Int32), Result(List<ChainOfCommandPositionDto>)
        9. IsInChainOfCommand | inputs: SupervisorPositionRefId(String), SubordinatePositionRefId(String), IncludeDottedLine(Boolean), IncludeOuHierarchy(Boolean), IncludeActiveDelegations(Boolean) | outputs: Result(Boolean) | ports out: True, False
        10. ChainOfCommandPositionFieldSelector | inputs: Position(Object) | outputs: RefId(String), Code(String), Title(String), OrgUnitCode(String), JobGradeRankOrder(Int32?), JobLevelCategory(String), ApprovalLimitAmount(Decimal?), ApprovalLimitCurrency(String), IsActive(Boolean?)

        === JAVASCRIPT RUNTIME & DTOs ===
        - Access workflow input: getInput('InputName')
        - Access workflow variable: variables.<VarName> or getVariable('VarName')
        - ChainOfCommandPositionDto fields: RefId, Code, Title, InternationalTitle, OrgUnitRefId, OrgUnitCode, OrgUnitName, JobCode, JobGradeCode, JobGradeRankOrder, JobLevelCategory, ApprovalLimitAmount, ApprovalLimitCurrency, IsPrimaryLeadership, IsActive
        - EffectiveManagerResolutionDto fields: StepOrder, ResolutionSource, NominalManagerPosition, EffectiveApproverPosition, IsDelegated, ActiveDelegation, ResolvedFromOrgUnitRefId
        """;
    }

    [KernelFunction("initialize_workflow")]
    [Description("เริ่มต้นสร้าง Elsa Flowchart Workflow ใหม่ (ล้าง Draft เดิม)")]
    public string InitializeWorkflow(
        [Description("ชื่อ Workflow")] string name,
        [Description("TenantId เช่น acme (ใส่ null ได้)")] string? tenantId = null)
    {
        Builder.Reset(name, tenantId);
        return $"Initialized workflow '{name}' (definitionId: {Builder.Definition.DefinitionId}).";
    }

    [KernelFunction("add_workflow_input")]
    [Description("เพิ่ม Input ให้กับ Workflow (เช่น PositionRef, Amount, Currency)")]
    public string AddWorkflowInput(
        [Description("ชื่อ Input")] string name,
        [Description("Type เช่น String, Decimal, Int32, Boolean")] string typeName = "String",
        [Description("คำอธิบายเพิ่มเติม")] string description = "")
    {
        var input = Builder.AddInput(name, typeName, name, description);
        return $"Added input '{input.Name}' ({input.Type}).";
    }

    [KernelFunction("add_workflow_output")]
    [Description("เพิ่ม Output ให้กับ Workflow")]
    public string AddWorkflowOutput(
        [Description("ชื่อ Output")] string name,
        [Description("Type เช่น String, Object, ChainOfCommandPositionDto")] string typeName = "Object")
    {
        var output = Builder.AddOutput(name, typeName, name);
        return $"Added output '{output.Name}' ({output.Type}).";
    }

    [KernelFunction("add_workflow_variable")]
    [Description("สร้างตัวแปรระดับ Workflow เพื่อใช้รับค่า Output จาก Activity และส่งต่อให้ Activity อื่น คืนค่าเป็น variableId (เช่น var-xxxxxxxx)")]
    public string AddWorkflowVariable(
        [Description("ชื่อตัวแปร")] string name,
        [Description("Type เช่น String, Int32, Boolean, ChainOfCommandPositionDto, ChainOfCommandPositionDto[]")] string typeName,
        [Description("ค่าเริ่มต้น (optional)")] string? defaultValue = null)
    {
        var variable = Builder.AddVariable(name, typeName, defaultValue);
        return $"Added variable '{variable.Name}' with id '{variable.Id}'.";
    }

    [KernelFunction("add_activity")]
    [Description("เพิ่ม Activity เข้าไปใน Flowchart คืนค่าเป็น activityId (เช่น act-xxxxxxxx)")]
    [RequiresUnreferencedCode("")]
    [RequiresDynamicCode("")]
    public string AddActivity(
        [Description("typeName เต็มจาก Catalog เช่น Elsa.Start, Elsa.FlowDecision, Villsource.FSH.Modules.Organization.Workflows.Activities.ChainOfCommand.ResolveEffectiveManager")] string typeName,
        [Description("ชื่อแสดงผลบน Flowchart")] string displayText,
        [Description("JSON object ของ inputs รูปแบบ: {\"PositionRefId\":{\"typeName\":\"String\",\"expression\":{\"type\":\"JavaScript\",\"value\":\"getInput('PositionRef')\"}}} (ถ้าไม่มีใส่ \"{}\")")] string inputsJson = "{}",
        [Description("JSON object ของ outputs รูปแบบ: {\"Result\":{\"typeName\":\"ChainOfCommandPositionDto\",\"memoryReference\":{\"id\":\"var-xxxx\"}}} (ถ้าไม่มีใส่ \"{}\")")] string outputsJson = "{}",
        [Description("ตั้งเป็น true เฉพาะจุดเริ่มต้น Workflow เช่น Elsa.Start")] bool canStartWorkflow = false)
    {
        var inputs = string.IsNullOrWhiteSpace(inputsJson)
            ? null
            : JsonSerializer.Deserialize<Dictionary<string, ElsaInputBinding>>(inputsJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        var outputs = string.IsNullOrWhiteSpace(outputsJson)
            ? null
            : JsonSerializer.Deserialize<Dictionary<string, ElsaOutputBinding>>(outputsJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        var node = Builder.AddActivity(typeName, displayText, inputs, outputs, canStartWorkflow);
        return $"Added activity '{node.Name}' (type: {node.Type}) with id '{node.Id}'.";
    }

    [KernelFunction("connect_activities")]
    [Description("เชื่อมเส้นระหว่าง 2 Activities ใน Flowchart")]
    public string ConnectActivities(
        [Description("activityId ต้นทาง")] string sourceActivityId,
        [Description("activityId ปลายทาง")] string targetActivityId,
        [Description("ชื่อ Port ขาออก เช่น Done, True, False, หรือชื่อ Branch ของ FlowFork")] string sourcePort = "Done",
        [Description("ชื่อ Port ขาเข้า (ปกติคือ In)")] string targetPort = "In")
    {
        Builder.Connect(sourceActivityId, targetActivityId, sourcePort, targetPort);
        return $"Connected '{sourceActivityId}' [{sourcePort}] -> '{targetActivityId}' [{targetPort}].";
    }

    [KernelFunction("validate_workflow")]
    [Description("ตรวจสอบความถูกต้องของ Workflow ทั้งหมด (Start/End, Connections, Variable References) ต้องเรียกทุกครั้งก่อนตอบผู้ใช้")]
    public string ValidateWorkflow()
    {
        var errors = Builder.Validate();
        if (errors.Count > 0)
            return "VALIDATION_FAILED:\n- " + string.Join("\n- ", errors);

        return "VALIDATION_PASSED: Workflow structure is valid and ready for export.";
    }
}

#endregion