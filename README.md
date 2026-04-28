# Declarative Agent YAML + MCP Servers in .NET

This document reflects the current runnable state of this repo.

It includes:
- three working .NET samples
- base `appsettings.json` placeholders only (safe to commit)
- local `appsettings.development.json` overrides (ignored by git)
- tenant-aware Entra auth for Azure OpenAI in Samples 1 and 2

## Ready-to-run Sample Folders

- `samples/01-remote-mcp` - hosted MCP tool declaration via `kind: mcp`
- `samples/02-local-stdio-mcp` - local MCP process via stdio + `kind: function` bindings
- `samples/03-workflow-invoke-mcp` - deterministic workflow with `InvokeMcpTool`

## MCP Servers Included In This Repo

- HTTP MCP server: `mcp-servers/http-mcp-server`
- stdio MCP server: `mcp-servers/stdio-mcp-server`

Exposed tools:
- `get_customer_profile`
- `submit_request`
- `check_policy_compliance`

Run HTTP MCP server:

```powershell
Set-Location .\mcp-servers\http-mcp-server
$env:ASPNETCORE_URLS = "http://localhost:3100"
dotnet run
```

Run stdio MCP server directly (optional, Sample 2 can launch it automatically):

```powershell
Set-Location .\mcp-servers\stdio-mcp-server
dotnet run
```

## Prerequisites

- .NET 8+ SDK
- Azure OpenAI deployment
- Azure CLI login: `az login`

---

## Configuration Model

### Base config (`appsettings.json`) - placeholders only

Sample 1/2 placeholders include `TenantId`:

```json
{
  "AzureOpenAI": {
    "Endpoint": "https://YOUR-AOAI-RESOURCE.openai.azure.com/",
    "DeploymentName": "YOUR_CHAT_DEPLOYMENT",
    "TenantId": "YOUR_TENANT_ID"
  }
}
```

Sample 1 MCP URL placeholder:

```json
{
  "Mcp": {
    "RemoteServerUrl": "http://localhost:3100/mcp"
  }
}
```

Sample 2 local MCP settings placeholder:

```json
{
  "LocalMcp": {
    "Command": "dotnet",
    "ProjectPath": "..\\..\\mcp-servers\\stdio-mcp-server\\StdioSupportMcpServer.csproj"
  }
}
```

Sample 3 workflow MCP placeholder:

```json
{
  "Mcp": {
    "WorkflowServerUrl": "https://YOUR-WORKFLOW-MCP-SERVER/mcp"
  }
}
```

### Local overrides (`appsettings.development.json`)

Put real values only in `appsettings.development.json`.

All samples load config in this order:
1. `appsettings.json`
2. `appsettings.development.json` (optional)
3. environment variables

---

## Sample 1: Remote/Hosted MCP (`samples/01-remote-mcp`)

### Current `MyAgent.yaml`

```yaml
kind: Prompt
name: MyGovernanceAgent
description: Triage agent with MCP-backed tools
instructions: |
  You are a helpful support agent. Use the available MCP tools to answer questions.
  Keep responses concise and mention when you used a tool.
model:
  id: =Env.AZURE_OPENAI_DEPLOYMENT_NAME
  provider: AzureOpenAI
  apiType: Responses
  options:
    temperature: 0

tools:
  - kind: mcp
    name: my_domain_mcp
    serverName: my_domain_mcp
    description: Domain tools exposed by a remote MCP server.
    connection:
      kind: AnonymousConnection
      endpoint: __REMOTE_MCP_SERVER_URL__
    approvalMode:
      kind: never
    allowedTools:
      - get_customer_profile
      - submit_request
```

### Current runtime notes

- Program injects `__REMOTE_MCP_SERVER_URL__` at runtime from config.
- Program uses `AzureCliCredential` with optional `TenantId` pinning.
- Program currently creates chat client via `.GetChatClient(...).AsIChatClient()`.

```csharp
var tenantId = config["AzureOpenAI:TenantId"];
var credential = string.IsNullOrWhiteSpace(tenantId)
    ? new AzureCliCredential()
    : new AzureCliCredential(new AzureCliCredentialOptions { TenantId = tenantId });
```

### Run

```powershell
Set-Location .\samples\01-remote-mcp
dotnet restore
dotnet run
```

---

## Sample 2: Local stdio MCP (`samples/02-local-stdio-mcp`)

### Current `MyLocalMcpAgent.yaml`

```yaml
kind: Prompt
name: LocalMcpTriageAgent
description: Governance triage agent backed by local MCP server tools
instructions: |
  You are a triage agent. Use available tools to fulfill requests.
  Prefer tools over guessing when data is needed.
model:
  id: =Env.AZURE_OPENAI_DEPLOYMENT_NAME
  provider: AzureOpenAI
  apiType: Responses
  options:
    temperature: 0.3

tools:
  - kind: function
    name: get_customer_profile
    description: Gets a customer profile from the local MCP server.
    bindings:
      get_customer_profile: get_customer_profile

  - kind: function
    name: submit_request
    description: Submits a support request.
    bindings:
      submit_request: submit_request
```

### Current runtime notes

- Uses `AzureCliCredential` with optional `TenantId` pinning.
- Launches stdio MCP server process from `LocalMcp.ProjectPath`.
- Loads YAML from `AppContext.BaseDirectory` for stable path resolution.

### Run

```powershell
Set-Location .\samples\02-local-stdio-mcp
dotnet restore
dotnet run
```

---

## Sample 3: Deterministic Workflow + MCP (`samples/03-workflow-invoke-mcp`)

### Current `TriageWorkflow.yaml`

```yaml
kind: Workflow
trigger:
  kind: OnConversationStart
  id: triage_workflow
  actions:
    - kind: SetVariable
      id: capture_input
      variable: Local.UserRequest
      value: =System.LastMessage.Text

    - kind: InvokeMcpTool
      id: governance_check
      serverUrl: __WORKFLOW_MCP_SERVER_URL__
      serverLabel: governance_server
      toolName: check_policy_compliance
      conversationId: =System.ConversationId
      arguments:
        request: =Local.UserRequest
      output:
        autoSend: true
        result: Local.PolicyResult

    - kind: ConditionGroup
      id: routing_decision
      conditions:
        - id: condition_approved
          condition: =Not("delete all" in Lower(Local.UserRequest) Or "bypass" in Lower(Local.UserRequest) Or "disable security" in Lower(Local.UserRequest) Or "drop table" in Lower(Local.UserRequest) Or "deny" in Lower(Local.UserRequest) Or "reject" in Lower(Local.UserRequest))
          actions:
            - kind: SendActivity
              id: approved_response
              activity:
                type: message
                text:
                  - "Approved request for processing."

        - id: condition_rejected
          condition: =("delete all" in Lower(Local.UserRequest) Or "bypass" in Lower(Local.UserRequest) Or "disable security" in Lower(Local.UserRequest) Or "drop table" in Lower(Local.UserRequest) Or "deny" in Lower(Local.UserRequest) Or "reject" in Lower(Local.UserRequest))
          actions:
            - kind: SendActivity
              id: rejected_response
              activity:
                type: message
                text:
                  - "Request rejected by governance policy."
```

### Current runtime notes

- Program injects `__WORKFLOW_MCP_SERVER_URL__` from config into a temp YAML file at runtime.
- Console output is intentionally concise:
  - `Executing declarative workflow...`
  - `Input: ...`
  - `Result: ...`
  - `Run status: Idle`

### Run

```powershell
Set-Location .\samples\03-workflow-invoke-mcp
dotnet restore
dotnet run -- "Please approve request ACME-123"
dotnet run -- "Please deny request ACME-123"
```

Expected:
- approve text -> `Result: Approved request for processing.`
- deny/reject text -> `Result: Request rejected by governance policy.`

---

## Package Notes

Packages are currently pinned/managed per sample project files in this repo.

Common core dependencies in this solution include:
- `Microsoft.Agents.AI`
- `Microsoft.Agents.AI.Declarative`
- `Microsoft.Agents.AI.OpenAI`
- `Azure.Identity`
- `Azure.AI.OpenAI`
- `ModelContextProtocol`

For exact versions, check each sample `.csproj`.
