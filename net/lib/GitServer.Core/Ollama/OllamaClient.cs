using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace GitServer.Core.Ollama;

public class OllamaClient
{
    private readonly HttpClient _http;
    public string BaseUrl { get; }
    public string Model { get; }

    public OllamaClient(string baseUrl, string model)
    {
        BaseUrl = baseUrl;
        Model = model;
        _http = new HttpClient();
    }

    public async Task ChatStreamAsync(List<Message> messages, Func<ChatResponse, Task> onChunk, CancellationToken ct = default)
    {
        var request = new ChatRequest
        {
            Model = Model,
            Messages = messages,
            Stream = true,
        };

        var json = JsonSerializer.Serialize(request);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var httpReq = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/api/chat") { Content = content };
        using var resp = await _http.SendAsync(httpReq, HttpCompletionOption.ResponseHeadersRead, ct);

        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"Ollama returned {(int)resp.StatusCode}: {body}");
        }

        using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);

        while (await reader.ReadLineAsync(ct) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var chunk = JsonSerializer.Deserialize<ChatResponse>(line);
            if (chunk is null)
                continue;

            await onChunk(chunk);
            if (chunk.Done)
                break;
        }
    }

    public async Task<string> ChatAsync(List<Message> messages, CancellationToken ct = default)
    {
        var request = new ChatRequest
        {
            Model = Model,
            Messages = messages,
            Stream = false,
        };

        var resp = await _http.PostAsJsonAsync($"{BaseUrl}/api/chat", request, ct);

        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"Ollama returned {(int)resp.StatusCode}: {body}");
        }

        var chatResp = await resp.Content.ReadFromJsonAsync<ChatResponse>(ct);
        return chatResp?.Message.Content ?? "";
    }

    public async Task PingAsync(CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"{BaseUrl}/api/tags", ct);
        if (!resp.IsSuccessStatusCode)
            throw new HttpRequestException($"Ollama returned status {(int)resp.StatusCode}");
    }
}
