using System.Text;
using System.Text.Json;
using OllamaModelBench.Models;

namespace OllamaModelBench.Reporting;

public class ResultStore(string resultsDir = "results")
{
    private static readonly JsonSerializerOptions Opts = new() { WriteIndented = true };

    private string JsonPath => Path.Combine(resultsDir, "model-results.json");
    private string LedgerPath => Path.Combine(resultsDir, "RESULTS.md");

    public List<ModelResult> Load()
    {
        if (!File.Exists(JsonPath)) return [];
        try { return JsonSerializer.Deserialize<List<ModelResult>>(File.ReadAllText(JsonPath), Opts) ?? []; }
        catch { return []; }
    }

    public void Append(IEnumerable<ModelResult> results)
    {
        Directory.CreateDirectory(resultsDir);
        var all = Load();
        all.AddRange(results);
        File.WriteAllText(JsonPath, JsonSerializer.Serialize(all, Opts));
    }

    public void WriteLedger(IReadOnlyList<ModelResult> runResults, Dictionary<string, ModelResult?> prior)
    {
        Directory.CreateDirectory(resultsDir);
        var all    = Load();
        var runs   = all.Select(r => r.RunAt.ToString("yyyy-MM-dd HH:mm")).Distinct().OrderDescending().ToList();
        var models = all.Select(r => r.Model).Distinct().OrderBy(m => m).ToList();

        var sb = new StringBuilder();
        sb.AppendLine("# OllamaModelBench — Results Ledger");
        sb.AppendLine();
        sb.AppendLine($"_Last updated: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC — {runs.Count} run(s) on record_");
        sb.AppendLine();

        var engine = runResults[0].Engine;

        // --- Latest run summary ---
        sb.AppendLine("## Latest Run");
        sb.AppendLine();
        sb.AppendLine($"**{runResults[0].RunAt:yyyy-MM-dd HH:mm} UTC** · engine: `{engine}`");
        sb.AppendLine();
        sb.AppendLine("| Model | Engine | Score | Chat | Code | Tool | Instruct | HApp | HTests | Think | ChatMs | CodeMs | HelloMs |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|");

        foreach (var r in runResults.OrderByDescending(r => r.TotalScore))
        {
            var p         = prior.GetValueOrDefault(r.Model);
            var scoreDiff = p is null ? "" : r.TotalScore > p.TotalScore ? $" ▲{r.TotalScore - p.TotalScore}" : r.TotalScore < p.TotalScore ? $" ▼{p.TotalScore - r.TotalScore}" : "";
            sb.AppendLine($"| {r.Model} | {r.Engine} | {r.TotalScore}/10{scoreDiff} | {B(r.ChatOk)} | {CodeStr(r)} | {ToolStr(r)} | {B(r.InstructionFollowed)} | {HAppStr(r)} | {HTestStr(r)} | {(r.ThinkRequired ? "yes" : "no")} | {r.LatencyChatMs} | {r.LatencyCodeMs} | {r.LatencyHelloMs} |");
        }

        sb.AppendLine();
        sb.AppendLine("**Legend:** ✅=pass ❌=fail ⚠️=partial");
        sb.AppendLine("- Code: pass=compiles+correct, `comp`=compiles but wrong answer");
        sb.AppendLine("- Tool: pass=proper tool_call, `text`=JSON as text (no structured call), fail=400 rejected");
        sb.AppendLine("- HApp: Hello World app compiled and printed correct output");
        sb.AppendLine("- HTests: Model-generated xUnit tests compiled and passed");
        sb.AppendLine();

        // --- Per-engine leaderboard (best score ever per model per engine) ---
        var engines = all.Select(r => r.Engine).Distinct().OrderBy(e => e).ToList();
        if (engines.Count > 1 || models.Count > 0)
        {
            sb.AppendLine("## Best Score per Model × Engine (all-time)");
            sb.AppendLine();
            var header = "| Model |" + string.Join("", engines.Select(e => $" {e} |"));
            sb.AppendLine(header);
            sb.AppendLine("|---|" + string.Join("", engines.Select(_ => "---|")));

            foreach (var m in models)
            {
                var row = $"| {m} |";
                foreach (var eng in engines)
                {
                    var best = all.Where(r => r.Model == m && r.Engine == eng)
                                  .OrderByDescending(r => r.TotalScore).FirstOrDefault();
                    row += best is null ? " — |" : $" {best.TotalScore}/10 |";
                }
                sb.AppendLine(row);
            }
            sb.AppendLine();
        }

        // --- History table (best score per model per run) ---
        if (runs.Count > 1)
        {
            sb.AppendLine("## Score History");
            sb.AppendLine();
            var header = "| Model |" + string.Join("", runs.Take(10).Select(r => $" {r} |"));
            sb.AppendLine(header);
            sb.AppendLine("|---|" + string.Join("", runs.Take(10).Select(_ => "---|")));

            foreach (var m in models)
            {
                var row = $"| {m} |";
                foreach (var run in runs.Take(10))
                {
                    var entry = all.Where(r => r.Model == m && r.RunAt.ToString("yyyy-MM-dd HH:mm") == run)
                                   .OrderByDescending(r => r.TotalScore).FirstOrDefault();
                    row += entry is null ? " — |" : $" {entry.TotalScore}/10 |";
                }
                sb.AppendLine(row);
            }
            sb.AppendLine();
        }

        // --- Run log ---
        sb.AppendLine("## Run Log");
        sb.AppendLine();
        foreach (var run in runs.Take(20))
        {
            var entries  = all.Where(r => r.RunAt.ToString("yyyy-MM-dd HH:mm") == run).OrderByDescending(r => r.TotalScore).ToList();
            var best     = entries.FirstOrDefault();
            var avgScore = entries.Count > 0 ? entries.Average(r => r.TotalScore).ToString("F1") : "—";
            sb.AppendLine($"- **{run} UTC** — {entries.Count} models, avg score {avgScore}/10, top: {best?.Model ?? "—"} ({best?.TotalScore}/10)");
        }

        File.WriteAllText(LedgerPath, sb.ToString());
    }

    public Dictionary<string, ModelResult> GetLatestPrior(IEnumerable<string> models, DateTime before)
    {
        var all = Load();
        return models.ToDictionary(
            m => m,
            m => all.Where(r => r.Model == m && r.RunAt < before)
                    .OrderByDescending(r => r.RunAt)
                    .FirstOrDefault()!);
    }

    private static string B(bool v) => v ? "✅" : "❌";
    private static string CodeStr(ModelResult r) => !r.CodeCompiles ? "❌" : r.CodeCorrect ? "✅" : "⚠️ comp";
    private static string ToolStr(ModelResult r) => !r.ToolSupported ? "❌" : r.ToolCallValid ? "✅" : "⚠️ text";
    private static string HAppStr(ModelResult r) => !r.HelloAppCompiles ? "❌" : r.HelloAppOutputCorrect ? "✅" : "⚠️ output";
    private static string HTestStr(ModelResult r) => !r.HelloTestCompiles ? "❌" : r.HelloTestsPassed ? "✅" : "⚠️ fail";
}
