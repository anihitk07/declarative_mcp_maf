using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;
using StdioSupportMcpServer;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddMcpServer(options =>
{
    options.ServerInfo = new()
    {
        Name = "SupportStdioMcpServer",
        Version = "1.0.0"
    };
})
.WithStdioServerTransport()
.WithTools<SupportTools>();

builder.Logging.AddConsole(options =>
{
    // Keep protocol output on stdout; logs go to stderr.
    options.LogToStandardErrorThreshold = LogLevel.Trace;
});

await builder.Build().RunAsync();
