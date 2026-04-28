using Microsoft.Agents.AI.Workflows;
using Microsoft.Agents.AI.Workflows.Declarative;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .AddJsonFile("appsettings.development.json", optional: true)
    .AddEnvironmentVariables()
    .Build();

var workflowMcpServerUrl = config["Mcp:WorkflowServerUrl"]
    ?? throw new InvalidOperationException("Mcp:WorkflowServerUrl is missing in appsettings.json");

Environment.SetEnvironmentVariable("WORKFLOW_MCP_SERVER_URL", workflowMcpServerUrl);

var input = args.Length > 0
    ? string.Join(" ", args)
    : "Please evaluate this customer request under governance policy.";

var workflowYamlPath = Path.Combine(AppContext.BaseDirectory, "TriageWorkflow.yaml");

if (!File.Exists(workflowYamlPath))
{
    throw new FileNotFoundException("TriageWorkflow.yaml not found in output folder.");
}

var workflowYaml = await File.ReadAllTextAsync(workflowYamlPath);
workflowYaml = workflowYaml.Replace("__WORKFLOW_MCP_SERVER_URL__", workflowMcpServerUrl, StringComparison.Ordinal);
var tempWorkflowPath = Path.Combine(Path.GetTempPath(), $"TriageWorkflow.{Guid.NewGuid():N}.yaml");
await File.WriteAllTextAsync(tempWorkflowPath, workflowYaml);

Console.WriteLine("Executing declarative workflow...");
Console.WriteLine($"Input: {input}");

var options = new DeclarativeWorkflowOptions(new LocalResponseAgentProvider())
{
    Configuration = config,
    McpToolHandler = new HttpMcpToolHandler()
};

Workflow workflow = DeclarativeWorkflowBuilder.Build<string>(
    workflowFile: tempWorkflowPath,
    options: options,
    inputTransform: message => new ChatMessage(ChatRole.User, message));

await using Run run = await InProcessExecution.Default.RunAsync(
    workflow,
    input,
    Guid.NewGuid().ToString());

var printedMessage = false;
foreach (WorkflowEvent workflowEvent in run.NewEvents)
{
    if (workflowEvent is MessageActivityEvent messageEvent)
    {
        Console.WriteLine($"Result: {messageEvent.Data}");
        printedMessage = true;
    }
}

if (!printedMessage)
{
    Console.WriteLine("Result: No workflow message was emitted.");
}

var status = await run.GetStatusAsync();
Console.WriteLine($"Run status: {status}");
