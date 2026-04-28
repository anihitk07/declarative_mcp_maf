# Sample 3 - Declarative Workflow (`InvokeMcpTool`)

Requires .NET 10 SDK.

## What this sample shows

- Deterministic workflow routing with explicit MCP tool invocation in `TriageWorkflow.yaml`.
- Full local workflow host execution using `DeclarativeWorkflowBuilder` and `InvokeMcpTool`.

## Before you run

1. Update `appsettings.json` with `Mcp.WorkflowServerUrl`.
2. Confirm the MCP server exposes the tool `check_policy_compliance`.
3. Sign in: `az login`.

## Run (full workflow execution)

1. Start the HTTP MCP server in a separate terminal:

```powershell
Set-Location ..\..\mcp-servers\http-mcp-server
$env:ASPNETCORE_URLS = "http://localhost:3100"
dotnet run
```

2. Run the workflow sample:

```powershell
dotnet restore
dotnet run -- "Please approve request ACME-123"
```

## Notes

- The workflow host emits execution events (`WorkflowStartedEvent`, `MessageActivityEvent`, and others) to console.
- `InvokeMcpTool` calls the MCP endpoint defined in `TriageWorkflow.yaml`.
- If your MCP server requires auth, update `HttpMcpToolHandler` in `WorkflowRuntimeSupport.cs` with appropriate HTTP/auth settings.
