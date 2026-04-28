using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol.Transport;
using OpenAI.Chat;

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .AddJsonFile("appsettings.development.json", optional: true)
    .AddEnvironmentVariables()
    .Build();

var endpoint = config["AzureOpenAI:Endpoint"]
    ?? throw new InvalidOperationException("AzureOpenAI:Endpoint is missing in appsettings.json");
var deploymentName = config["AzureOpenAI:DeploymentName"]
    ?? throw new InvalidOperationException("AzureOpenAI:DeploymentName is missing in appsettings.json");
var tenantId = config["AzureOpenAI:TenantId"];
var localMcpCommand = config["LocalMcp:Command"] ?? "dotnet";
var localMcpProjectPath = config["LocalMcp:ProjectPath"]
    ?? throw new InvalidOperationException("LocalMcp:ProjectPath is missing in appsettings.json");

Environment.SetEnvironmentVariable("AZURE_OPENAI_DEPLOYMENT_NAME", deploymentName);

var credential = string.IsNullOrWhiteSpace(tenantId)
    ? new AzureCliCredential()
    : new AzureCliCredential(new AzureCliCredentialOptions { TenantId = tenantId });

IChatClient chatClient = new AzureOpenAIClient(new Uri(endpoint), credential)
    .GetChatClient(deploymentName)
    .AsIChatClient();

await using var mcpClient = await McpClientFactory.CreateAsync(
    new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = "MyLocalMcpServer",
        Command = localMcpCommand,
        Arguments = ["run", "--project", localMcpProjectPath]
    }));

var mcpTools = await mcpClient.ListToolsAsync();
var aiFunctions = mcpTools.Cast<AIFunction>().ToList();

var yamlPath = Path.Combine(AppContext.BaseDirectory, "MyLocalMcpAgent.yaml");
var yaml = await File.ReadAllTextAsync(yamlPath);
var factory = new ChatClientPromptAgentFactory(chatClient, aiFunctions);
var agent = await factory.CreateFromYamlAsync(yaml);

var result = await agent.RunAsync("Get profile for customer 12345");
Console.WriteLine(result);
