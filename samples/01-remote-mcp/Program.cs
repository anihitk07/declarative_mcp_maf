using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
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
var remoteMcpServerUrl = config["Mcp:RemoteServerUrl"]
    ?? throw new InvalidOperationException("Mcp:RemoteServerUrl is missing in appsettings.json");

Environment.SetEnvironmentVariable("AZURE_OPENAI_DEPLOYMENT_NAME", deploymentName);
Environment.SetEnvironmentVariable("REMOTE_MCP_SERVER_URL", remoteMcpServerUrl);

var credential = string.IsNullOrWhiteSpace(tenantId)
    ? new AzureCliCredential()
    : new AzureCliCredential(new AzureCliCredentialOptions { TenantId = tenantId });

AzureOpenAIClient openAiClient = new(new Uri(endpoint), credential);

IChatClient chatClient = openAiClient
    .GetChatClient(deploymentName)
    .AsIChatClient();

var yamlPath = Path.Combine(AppContext.BaseDirectory, "MyAgent.yaml");
var yaml = await File.ReadAllTextAsync(yamlPath);
yaml = yaml.Replace("__REMOTE_MCP_SERVER_URL__", remoteMcpServerUrl, StringComparison.Ordinal);
var factory = new ChatClientPromptAgentFactory(chatClient);
var agent = await factory.CreateFromYamlAsync(yaml);

var result = await agent.RunAsync("Get profile for customer 12345");
Console.WriteLine(result);
