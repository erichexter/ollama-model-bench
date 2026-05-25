using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace OllamaModelBench.AgenticEval;

/// <summary>
/// Tracks two things per model run:
///   1. The model's MAX context window (queried from Ollama /api/show)
///   2. Peak ACTUAL tokens used (parsed from aider stdout "Tokens: X sent, Y received")
/// Together these tell us how close the run pushed against the model's ceiling.
/// </summary>
public static partial class ContextTracker
{
    // Matches "Tokens: 2.5k sent, 61 received" — k/M suffix optional
    [GeneratedRegex(@"Tokens:\s+([\d,.]+[kKmM]?)\s+sent,\s+([\d,.]+[kKmM]?)\s+received", RegexOptions.Compiled)]
    private static partial Regex TokenRegex();

    private static readonly Dictionary<string, int> _ctxCache = new();
    private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(5) };

    /// <summary>Returns model's max context window, or 0 on failure.</summary>
    public static async Task<int> GetMaxContextAsync(string model, string ollamaUrl = "http://localhost:11434")
    {
        if (_ctxCache.TryGetValue(model, out var cached)) return cached;

        try
        {
            var body = new JsonObject { ["name"] = model }.ToJsonString();
            var resp = await _http.PostAsync(
                $"{ollamaUrl}/api/show",
                new StringContent(body, System.Text.Encoding.UTF8, "application/json"));
            resp.EnsureSuccessStatusCode();
            var json = JsonNode.Parse(await resp.Content.ReadAsStringAsync());

            // model_info contains a key like "<arch>.context_length"
            var info = json?["model_info"] as JsonObject;
            if (info is null) return 0;
            foreach (var kv in info)
                if (kv.Key.EndsWith(".context_length") && int.TryParse(kv.Value?.ToString(), out var n))
                {
                    _ctxCache[model] = n;
                    return n;
                }
        }
        catch { }
        return 0;
    }

    /// <summary>
    /// Parses every "Tokens: X sent, Y received" line in aider stdout.
    /// Returns (peakSent, peakReceived, totalTurns) — peak across turns is what hits the limit.
    /// </summary>
    public static (int PeakSent, int PeakReceived, int Turns) ParseAiderTokens(string stdout)
    {
        if (string.IsNullOrEmpty(stdout)) return (0, 0, 0);
        var peakSent = 0;
        var peakRecv = 0;
        var turns = 0;
        foreach (Match m in TokenRegex().Matches(stdout))
        {
            turns++;
            var sent = ParseTokenCount(m.Groups[1].Value);
            var recv = ParseTokenCount(m.Groups[2].Value);
            if (sent > peakSent) peakSent = sent;
            if (recv > peakRecv) peakRecv = recv;
        }
        return (peakSent, peakRecv, turns);
    }

    private static int ParseTokenCount(string raw)
    {
        var s = raw.Trim().Replace(",", "");
        double mult = 1;
        if (s.EndsWith('k') || s.EndsWith('K')) { mult = 1_000; s = s[..^1]; }
        else if (s.EndsWith('m') || s.EndsWith('M')) { mult = 1_000_000; s = s[..^1]; }
        return double.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, out var n)
            ? (int)(n * mult) : 0;
    }
}
