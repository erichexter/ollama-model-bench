using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace OllamaModelBench.Runners;

/// <summary>
/// Targets llama.cpp's standalone llama-server via its OpenAI-compatible /v1/chat/completions endpoint.
/// Also works with any OpenAI-compatible host (TabbyAPI, LM Studio server, vLLM, etc.).
/// Identical behavior contract to OllamaRunner so they're interchangeable.
/// </summary>
public class LlamaCppRunner(string baseUrl = "http://localhost:8080", string apiKey = "no-key") : IOllamaRunner
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(120) };

    public async Task<GenerateResponse> GenerateAsync(string model, string prompt, bool think = false, int numPredict = 300, CancellationToken ct = default)
    {
        // llama-server has no native "generate" — emulate via single-message chat completion
        var payload = new JsonObject
        {
            ["model"]       = model,
            ["messages"]    = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = prompt }),
            ["max_tokens"]  = numPredict,
            ["temperature"] = 0.0,
            ["seed"]        = 42,
            ["top_p"]       = 1.0,
            ["stream"]      = false,
        };

        var sw = Stopwatch.StartNew();
        try
        {
            using var req = BuildRequest("/v1/chat/completions", payload);
            var resp = await Http.SendAsync(req, ct);
            resp.EnsureSuccessStatusCode();
            var json = JsonNode.Parse(await resp.Content.ReadAsStringAsync(ct));
            sw.Stop();

            var text = json?["choices"]?[0]?["message"]?["content"]?.GetValue<string>() ?? "";
            return new GenerateResponse(true, text.Trim(), (int)sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new GenerateResponse(false, "", (int)sw.ElapsedMilliseconds, ex.Message);
        }
    }

    public async Task<ChatResponse> ChatAsync(string model, string prompt, IReadOnlyList<Tool> tools, bool think = false, CancellationToken ct = default)
    {
        var toolsArray = new JsonArray();
        foreach (var t in tools)
        {
            var props = new JsonObject();
            foreach (var (k, v) in t.Parameters.Properties)
                props[k] = new JsonObject { ["type"] = v.Type, ["description"] = v.Description };

            toolsArray.Add(new JsonObject
            {
                ["type"] = "function",
                ["function"] = new JsonObject
                {
                    ["name"]        = t.Name,
                    ["description"] = t.Description,
                    ["parameters"]  = new JsonObject
                    {
                        ["type"]       = t.Parameters.Type,
                        ["properties"] = props,
                        ["required"]   = new JsonArray(t.Parameters.Required.Select(r => JsonValue.Create(r)).ToArray<JsonNode?>())
                    }
                }
            });
        }

        var payload = new JsonObject
        {
            ["model"]       = model,
            ["messages"]    = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = prompt }),
            ["tools"]       = toolsArray,
            ["max_tokens"]  = 200,
            ["temperature"] = 0.0,
            ["seed"]        = 42,
            ["top_p"]       = 1.0,
            ["stream"]      = false,
        };

        var sw = Stopwatch.StartNew();
        try
        {
            using var req = BuildRequest("/v1/chat/completions", payload);
            var resp = await Http.SendAsync(req, ct);

            if (resp.StatusCode == HttpStatusCode.BadRequest)
            {
                sw.Stop();
                return new ChatResponse(false, null, null, (int)sw.ElapsedMilliseconds, WasRejected: true);
            }

            resp.EnsureSuccessStatusCode();
            var json = JsonNode.Parse(await resp.Content.ReadAsStringAsync(ct));
            sw.Stop();

            var msg       = json?["choices"]?[0]?["message"];
            var toolCalls = msg?["tool_calls"]?.AsArray();
            if (toolCalls is { Count: > 0 })
            {
                var fn        = toolCalls[0]?["function"];
                var name      = fn?["name"]?.GetValue<string>() ?? "";
                var argsJson  = fn?["arguments"]?.GetValue<string>() ?? "{}";  // OpenAI format: arguments is a JSON string
                var args      = new Dictionary<string, object?>();
                try
                {
                    if (JsonNode.Parse(argsJson) is JsonObject argsObj)
                        foreach (var kv in argsObj)
                            args[kv.Key] = kv.Value?.ToString();
                }
                catch { /* malformed args still counts as tool_call attempt */ }
                return new ChatResponse(true, null, new ToolCall(name, args), (int)sw.ElapsedMilliseconds);
            }

            var text = msg?["content"]?.GetValue<string>()?.Trim() ?? "";
            return new ChatResponse(true, text, null, (int)sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new ChatResponse(false, null, null, (int)sw.ElapsedMilliseconds, Error: ex.Message);
        }
    }

    public async Task<IReadOnlyList<string>> ListModelsAsync(CancellationToken ct = default)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}/v1/models");
            req.Headers.Add("Authorization", $"Bearer {apiKey}");
            var resp = await Http.SendAsync(req, ct);
            resp.EnsureSuccessStatusCode();
            var json = JsonNode.Parse(await resp.Content.ReadAsStringAsync(ct));
            return json?["data"]?.AsArray()
                .Select(m => m?["id"]?.GetValue<string>() ?? "")
                .Where(n => n.Length > 0)
                .ToList() ?? [];
        }
        catch { return []; }
    }

    public Task UnloadAsync(string model, CancellationToken ct = default)
    {
        // llama-server runs one model per process; nothing to unload via API.
        // If the harness needs to swap models, the orchestrator should kill/restart the process.
        return Task.CompletedTask;
    }

    private HttpRequestMessage BuildRequest(string path, JsonNode payload)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}{path}")
        {
            Content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json")
        };
        req.Headers.Add("Authorization", $"Bearer {apiKey}");
        return req;
    }
}
