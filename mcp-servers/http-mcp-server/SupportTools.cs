using ModelContextProtocol.Server;
using System.ComponentModel;

namespace HttpSupportMcpServer;

[McpServerToolType]
public class SupportTools
{
    [McpServerTool(Name = "get_customer_profile"), Description("Get a mock customer profile by customer id.")]
    public CustomerProfile GetCustomerProfile(
        [Description("Customer id, for example 12345")] string customer_id)
    {
        var customerId = customer_id;
        Console.WriteLine($"[MCP] get_customer_profile invoked with customer_id={customerId}");
        return new CustomerProfile
        {
            CustomerId = customerId,
            FullName = "Contoso Customer " + customerId,
            Tier = customerId.EndsWith("5", StringComparison.Ordinal) ? "Premium" : "Standard",
            Email = $"customer{customerId}@contoso.example",
            LastUpdatedUtc = DateTimeOffset.UtcNow
        };
    }

    [McpServerTool(Name = "submit_request"), Description("Submit a mock support request and return a ticket id.")]
    public TicketResult SubmitRequest(
        [Description("Short request summary")] string summary,
        [Description("Optional priority: low, medium, high")] string priority = "medium")
    {
        Console.WriteLine($"[MCP] submit_request invoked summary='{summary}', priority='{priority}'");
        return new TicketResult
        {
            TicketId = "REQ-" + DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Status = "submitted",
            Priority = priority,
            Summary = summary
        };
    }

    [McpServerTool(Name = "check_policy_compliance"), Description("Run a mock governance policy check for a request.")]
    public ComplianceResult CheckPolicyCompliance(
        [Description("Request text to evaluate")] string request)
    {
        Console.WriteLine($"[MCP] check_policy_compliance invoked request='{request}'");
        string[] blocked = ["delete all", "bypass", "disable security", "drop table", "deny", "reject"];
        bool isBlocked = blocked.Any(term => request.Contains(term, StringComparison.OrdinalIgnoreCase));

        return new ComplianceResult
        {
            Approved = !isBlocked,
            Reason = isBlocked
                ? "Request contains blocked policy keywords."
                : "Request complies with baseline policy checks."
        };
    }
}

public sealed class CustomerProfile
{
    public required string CustomerId { get; init; }
    public required string FullName { get; init; }
    public required string Tier { get; init; }
    public required string Email { get; init; }
    public required DateTimeOffset LastUpdatedUtc { get; init; }
}

public sealed class TicketResult
{
    public required string TicketId { get; init; }
    public required string Status { get; init; }
    public required string Priority { get; init; }
    public required string Summary { get; init; }
}

public sealed class ComplianceResult
{
    public required bool Approved { get; init; }
    public required string Reason { get; init; }
}
