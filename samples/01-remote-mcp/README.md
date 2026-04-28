# Sample 1 - Remote MCP (`kind: mcp`)

Requires .NET 10 SDK.

## What this sample shows

- Declarative prompt agent uses a hosted MCP server directly from YAML.
- No explicit MCP client wiring in C#.

## Before you run

1. Update `appsettings.json` with:
   - `AzureOpenAI.Endpoint`
   - `AzureOpenAI.DeploymentName`
   - `Mcp.RemoteServerUrl`
2. Sign in: `az login`

## Run

```powershell
dotnet restore
dotnet run
```

## Notes

- YAML maps to environment variables set from `appsettings.json` in `Program.cs`.
- `allowedTools` in `MyAgent.yaml` should match actual tool names on your MCP server.
