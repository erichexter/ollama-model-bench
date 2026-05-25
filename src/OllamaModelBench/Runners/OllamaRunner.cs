using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace OllamaModelBench.Runners;

public class OllamaRunner(string baseUrl = "http://localhost:11434") : IOllamaRunner
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(120) };
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    public async Task<GenerateResponse> GenerateAsync(string model, string prompt, bool think = false, int numPredict = 300, CancellationToken ct = default)
    {
        var payload = new JsonObject
        {
            ["model"] = model,
            ["prompt"] = prompt,
            ["stream"] = false,
            ["think"] = think,
            ["options"] = new JsonObject
            {
                ["num_predict"] = numPredict,
                ["temperature"] = 0.0,
                ["seed"] = 42,
                ["top_p"] = 1.0
            }
        };

        var sw = Stopwatch.StartNew();
        try
        {
            var content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json");
            var resp = await Http.PostAsync($"{baseUrl}/api/generate", content, ct);
            resp.EnsureSuccessStatusCode();
            var json = JsonNode.Parse(await resp.Content.ReadAsStringAsync(ct));
            sw.Stop();
            var text = json?["response"]?.GetValue<string>() ?? "";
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
                    ["name"] = t.Name,
                    ["description"] = t.Description,
                    ["parameters"] = new JsonObject
                    {
                        ["type"] = t.Parameters.Type,
                        ["properties"] = props,
                        ["required"] = new JsonArray(t.Parameters.Required.Select(r => JsonValue.Create(r)).ToArray<JsonNode?>())
                    }
                }
            });
        }

        var payload = new JsonObject
        {
            ["model"] = model,
            ["messages"] = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = prompt }),
            ["tools"] = toolsArray,
            ["stream"] = false,
            ["think"] = think,
            ["options"] = new JsonObject
            {
                ["num_predict"] = 200,
                ["temperature"] = 0.0,
                ["seed"] = 42,
                ["top_p"] = 1.0
            }
        };

        var sw = Stopwatch.StartNew();
        try
        {
            var content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json");
            var resp = await Http.PostAsync($"{baseUrl}/api/chat", content, ct);

            if (resp.StatusCode == HttpStatusCode.BadRequest)
            {
                sw.Stop();
                return new ChatResponse(false, null, null, (int)sw.ElapsedMilliseconds, WasRejected: true);
            }

            resp.EnsureSuccessStatusCode();
            var json = JsonNode.Parse(await resp.Content.ReadAsStringAsync(ct));
            sw.Stop();

            var msg = json?["message"];
            var toolCalls = msg?["tool_calls"]?.AsArray();
            if (toolCalls is { Count: > 0 })
            {
                var fn = toolCalls[0]?["function"];
                var name = fn?["name"]?.GetValue<string>() ?? "";
                var argsNode = fn?["arguments"];
                var args = new Dictionary<string, object?>();
                if (argsNode is JsonObject argsObj)
                    foreach (var kv in argsObj)
                        args[kv.Key] = kv.Value?.ToString();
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
            var resp = await Http.GetStringAsync($"{baseUrl}/api/tags", ct);
            var json = JsonNode.Parse(resp);
            return json?["models"]?.AsArray()
                .Select(m => m?["name"]?.GetValue<string>() ?? "")
                .Where(n => n.Length > 0)
                .ToList() ?? [];
        }
        catch { return []; }
    }

    public async Task UnloadAsync(string model, CancellationToken ct = default)
    {
        try
        {
            var payload = JsonSerializer.Serialize(new { model, keep_alive = "0" });
            await Http.PostAsync($"{baseUrl}/api/generate",
                new StringContent(payload, Encoding.UTF8, "application/json"), ct);
        }
        catch { }
    }
}
