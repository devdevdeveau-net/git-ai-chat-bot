using System.Text.Json;
using GitServer.Core.Git;
using GitServer.Core.Ollama;
using GitServer.Core.Prompt;

var ollamaUrl = Environment.GetEnvironmentVariable("OLLAMA_URL") ?? "http://localhost:11434";
var model = Environment.GetEnvironmentVariable("MODEL") ?? "llama3.2";
var addr = Environment.GetEnvironmentVariable("ADDR") ?? "http://localhost:8080";

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(addr);

var app = builder.Build();
var client = new OllamaClient(ollamaUrl, model);

app.MapPost("/ask", async (HttpContext ctx) =>
{
    var body = await ctx.Request.ReadFromJsonAsync<AskRequest>();
    if (body is null || string.IsNullOrWhiteSpace(body.Question))
    {
        ctx.Response.StatusCode = 400;
        await ctx.Response.WriteAsync("question is required");
        return;
    }

    var repoContext = "";
    if (!string.IsNullOrEmpty(body.RepoPath))
    {
        var repo = new GitRepo(body.RepoPath);
        repoContext = await repo.ContextAsync();
    }

    var messages = PromptBuilder.Build(body.Question, repoContext);

    ctx.Response.Headers.ContentType = "text/event-stream";
    ctx.Response.Headers.CacheControl = "no-cache";
    ctx.Response.Headers.Connection = "keep-alive";

    try
    {
        await client.ChatStreamAsync(messages, async chunk =>
        {
            var data = JsonSerializer.Serialize(new { content = chunk.Message.Content, done = chunk.Done });
            await ctx.Response.WriteAsync($"data: {data}\n\n");
            await ctx.Response.Body.FlushAsync();
        }, ctx.RequestAborted);
    }
    catch (Exception ex)
    {
        var data = JsonSerializer.Serialize(new { error = ex.Message });
        await ctx.Response.WriteAsync($"data: {data}\n\n");
        await ctx.Response.Body.FlushAsync();
    }
});

app.MapGet("/health", async (HttpContext ctx) =>
{
    var status = new Dictionary<string, string> { ["status"] = "ok" };

    try
    {
        await client.PingAsync(ctx.RequestAborted);
        status["ollama"] = "connected";
    }
    catch (Exception ex)
    {
        status["status"] = "degraded";
        status["ollama"] = ex.Message;
        ctx.Response.StatusCode = 503;
    }

    await ctx.Response.WriteAsJsonAsync(status);
});

Console.WriteLine($"Starting git-server on {addr} (ollama={ollamaUrl}, model={model})");
app.Run();

record AskRequest(string Question, string? RepoPath);
