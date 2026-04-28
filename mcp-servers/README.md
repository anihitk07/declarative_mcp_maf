# MCP Servers for Sample Projects

This folder contains two MCP servers that work with the sample agent projects.

Requires .NET 10 SDK.

## Servers

- `http-mcp-server`: HTTP MCP endpoint for `samples/01-remote-mcp` and workflow sample URL usage.
- `stdio-mcp-server`: stdio MCP server for `samples/02-local-stdio-mcp`.

Both servers expose these tools:
- `get_customer_profile`
- `submit_request`
- `check_policy_compliance`

## Run HTTP MCP server

```powershell
Set-Location .\mcp-servers\http-mcp-server
$env:ASPNETCORE_URLS = "http://localhost:3100"
dotnet run
```

MCP endpoint URL:
- `http://localhost:3100/mcp`

## Run stdio MCP server

```powershell
Set-Location .\mcp-servers\stdio-mcp-server
dotnet run
```

This server is intended to be launched by an MCP client transport over stdio.

## Tool behavior

- `get_customer_profile(customerId)` returns mock profile data.
- `submit_request(summary, priority)` returns mock ticket info.
- `check_policy_compliance(request)` returns `{ approved, reason }`.
