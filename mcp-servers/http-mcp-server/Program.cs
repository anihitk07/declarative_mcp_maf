using HttpSupportMcpServer;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMcpServer(options =>
{
    options.ServerInfo = new()
    {
        Name = "SupportHttpMcpServer",
        Version = "1.0.0"
    };
})
.WithHttpTransport(options =>
{
    options.Stateless = true;
})
.WithTools<SupportTools>();

var app = builder.Build();

app.MapMcp("/mcp");

app.Run();
