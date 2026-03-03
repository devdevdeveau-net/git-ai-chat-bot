using System.CommandLine;
using System.Text.Json;
using GitServer.Core.Git;
using GitServer.Core.Ollama;
using GitServer.Core.Prompt;

var ollamaUrlOption = new Option<string>("--ollama-url") { DefaultValueFactory = _ => Environment.GetEnvironmentVariable("OLLAMA_URL") ?? "http://localhost:11434", Description = "Ollama API base URL", Recursive = true };
var modelOption = new Option<string>("--model") { DefaultValueFactory = _ => Environment.GetEnvironmentVariable("MODEL") ?? "llama3.2", Description = "Ollama model to use", Recursive = true };

var root = new RootCommand("Local Ollama-powered git assistant");

// serve command
var addrOption = new Option<string>("--addr") { DefaultValueFactory = _ => Environment.GetEnvironmentVariable("ADDR") ?? "http://localhost:8080", Description = "Listen address" };
var serveCmd = new Command("serve", "Start the REST API server");
serveCmd.Add(addrOption);
serveCmd.SetAction(async (parseResult, ct) =>
{
    var ollamaUrl = parseResult.GetValue(ollamaUrlOption)!;
    var model = parseResult.GetValue(modelOption)!;
    var addr = parseResult.GetValue(addrOption)!;
    var client = new OllamaClient(ollamaUrl, model);

    var builder = WebApplication.CreateBuilder();
    builder.WebHost.UseUrls(addr);
    var app = builder.Build();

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
    await app.RunAsync(ct);
});

var repoOption = new Option<string?>("--repo") { Description = "Path to git repository for context" };
var questionArg = new Argument<string>("question") { Description = "The git question to ask" };
var askCmd = new Command("ask", "Ask a git question");
askCmd.Add(repoOption);
askCmd.Add(questionArg);
askCmd.SetAction(async (parseResult, ct) =>
{
    var ollamaUrl = parseResult.GetValue(ollamaUrlOption)!;
    var model = parseResult.GetValue(modelOption)!;
    var repoPath = parseResult.GetValue(repoOption);
    var question = parseResult.GetValue(questionArg)!;

    var client = new OllamaClient(ollamaUrl, model);

    var repoContext = "";
    if (!string.IsNullOrEmpty(repoPath))
    {
        var absPath = Path.GetFullPath(repoPath);
        var repo = new GitRepo(absPath);
        if (await repo.IsRepoAsync())
        {
            repoContext = await repo.ContextAsync();
        }
        else
        {
            Console.Error.WriteLine($"Warning: {absPath} is not a git repository");
        }
    }

    var messages = PromptBuilder.Build(question, repoContext);

    await client.ChatStreamAsync(messages, chunk =>
    {
        Console.Write(chunk.Message.Content);
        return Task.CompletedTask;
    }, ct);
    Console.WriteLine();
});

root.Add(serveCmd);
root.Add(askCmd);

var config = new CommandLineConfiguration(root);
return await config.InvokeAsync(args);

record AskRequest(string Question, string? RepoPath);
