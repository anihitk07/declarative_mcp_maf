using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows.Declarative;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using System.Text.Json;
using System.Text.Json.Nodes;

internal sealed class LocalResponseAgentProvider : ResponseAgentProvider
{
    public override Task<string> CreateConversationAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Guid.NewGuid().ToString());
    }

    public override Task<ChatMessage> CreateMessageAsync(string conversationId, ChatMessage conversationMessage, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(conversationMessage);
    }

    public override Task<ChatMessage> GetMessageAsync(string conversationId, string messageId, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("GetMessageAsync is not required for this sample workflow.");
    }

    public override async IAsyncEnumerable<ChatMessage> GetMessagesAsync(
        string conversationId,
        int? limit = null,
        string? after = null,
        string? before = null,
        bool newestFirst = false,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        yield break;
    }

    public override async IAsyncEnumerable<AgentResponseUpdate> InvokeAgentAsync(
        string agentId,
        string? agentVersion,
        string? conversationId,
        IEnumerable<ChatMessage>? messages,
        IDictionary<string, object?>? inputArguments,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        yield break;
    }
}

internal sealed class HttpMcpToolHandler : IMcpToolHandler
{
    public async Task<McpServerToolResultContent> InvokeToolAsync(
        string serverUrl,
        string? serverLabel,
        string toolName,
        IDictionary<string, object?>? arguments,
        IDictionary<string, string>? headers,
        string? connectionName,
        CancellationToken cancellationToken)
    {
        var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(serverUrl),
            TransportMode = HttpTransportMode.StreamableHttp
        });

        await using var client = await McpClient.CreateAsync(
            transport,
            clientOptions: new McpClientOptions(),
            loggerFactory: null,
            cancellationToken: cancellationToken);

        var callArgs = arguments?.ToDictionary(kvp => kvp.Key, kvp => (object?)kvp.Value)
            ?? new Dictionary<string, object?>();

        var callResult = await client.CallToolAsync(
            toolName: toolName,
            arguments: callArgs,
            cancellationToken: cancellationToken);

        string output = "Rejected";
        bool? approved = null;

        if (callResult.StructuredContent is not null)
        {
            var rawJson = JsonSerializer.Serialize(callResult.StructuredContent);

            // The workflow conditions use camelCase paths (for example, Local.PolicyResult.approved).
            // Normalize known PascalCase fields from tool results to avoid false condition routing.
            var node = JsonNode.Parse(rawJson);
            if (node is JsonObject jsonObject)
            {
                if (jsonObject["approved"] is null && jsonObject["Approved"] is not null)
                {
                    jsonObject["approved"] = jsonObject["Approved"];
                }

                if (jsonObject["reason"] is null && jsonObject["Reason"] is not null)
                {
                    jsonObject["reason"] = jsonObject["Reason"];
                }

                approved = jsonObject["approved"]?.GetValue<bool>();
            }
        }
        else
        {
            var firstText = callResult.Content
                .OfType<TextContentBlock>()
                .FirstOrDefault()?.Text;

            if (!string.IsNullOrWhiteSpace(firstText))
            {
                if (firstText.Contains("\"approved\":true", StringComparison.OrdinalIgnoreCase))
                {
                    approved = true;
                }
                else if (firstText.Contains("\"approved\":false", StringComparison.OrdinalIgnoreCase))
                {
                    approved = false;
                }
            }
        }

        output = approved == true ? "Approved" : "Rejected";

        return new McpServerToolResultContent(output);
    }
}
