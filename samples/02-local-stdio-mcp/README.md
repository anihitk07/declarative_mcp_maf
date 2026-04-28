# Sample 2 - Local MCP over stdio (`kind: function` + bindings)

Requires .NET 10 SDK.

## What this sample shows

- Local MCP server process started via stdio transport from C#.
- Tools discovered at runtime and bound to declarative YAML functions.

## Before you run

1. Update `appsettings.json`:
   - `AzureOpenAI.Endpoint`
   - `AzureOpenAI.DeploymentName`
   - `LocalMcp.Command` (usually `dotnet`)
   - `LocalMcp.ProjectPath`
2. Ensure your local MCP project can run with:
   `dotnet run --project <your-path>`
3. Sign in: `az login`

## Run

```powershell
dotnet restore
dotnet run
```

## Notes

- YAML `bindings` names must match tool names returned by your MCP server.
- If a tool name differs, update `MyLocalMcpAgent.yaml` accordingly.
