using System.Text;
using System.Text.Json;

namespace OllamaModelBench.AgenticEval;

public class AgenticResultStore(string resultsDir = "results")
{
    private static readonly JsonSerializerOptions Opts = new() { WriteIndented = true };
    private string JsonPath   => Path.Combine(resultsDir, "agentic-results.json");
    private string LedgerPath => Path.Combine(resultsDir, "AGENTIC_RESULTS.md");

    public List<AgenticResult> Load()
    {
        if (!File.Exists(JsonPath)) return [];
        try { return JsonSerializer.Deserialize<List<AgenticResult>>(File.ReadAllText(JsonPath), Opts) ?? []; }
        catch { return []; }
    }

    public void Append(IEnumerable<AgenticResult> results)
    {
        Directory.CreateDirectory(resultsDir);
        var all = Load();
        all.AddRange(results);
        File.WriteAllText(JsonPath, JsonSerializer.Serialize(all, Opts));
    }

    public void WriteLedger()
    {
        Directory.CreateDirectory(resultsDir);
        var all = Load();
        if (all.Count == 0) { File.WriteAllText(LedgerPath, "# Agentic Results\n\n_No runs yet._\n"); return; }

        var sb = new StringBuilder();
        sb.AppendLine("# OllamaModelBench — Agentic Eval Results");
        sb.AppendLine();
        sb.AppendLine($"_Last updated: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC — {all.Count} run(s) on record_");
        sb.AppendLine();
        sb.AppendLine("Scoring (0-100 per task):");
        sb.AppendLine("- 60 pts: final verify command exits 0");
        sb.AppendLine("- 20 pts: passed on iteration ≤ 2");
        sb.AppendLine("- 10 pts: no syntax/compile errors in intermediates");
        sb.AppendLine("- 10 pts: edit-format clean (no malformed tool/edit blocks)");
        sb.AppendLine();

        // Per-model summary (avg + best score)
        var models = all.Select(r => r.Model).Distinct().OrderBy(m => m).ToList();
        sb.AppendLine("## Per-Model Summary");
        sb.AppendLine();
        sb.AppendLine("| Model | Tasks Run | Avg Score | Best Score | Pass Rate | Avg Wall(s) |");
        sb.AppendLine("|---|---|---|---|---|---|");
        foreach (var m in models.OrderByDescending(m => all.Where(r => r.Model == m).Average(r => r.Score)))
        {
            var rows = all.Where(r => r.Model == m).ToList();
            var avg  = rows.Average(r => r.Score);
            var best = rows.Max(r => r.Score);
            var pass = rows.Count(r => r.VerifyPassed) * 100 / rows.Count;
            var wall = rows.Average(r => r.WallTimeMs) / 1000.0;
            sb.AppendLine($"| {m} | {rows.Count} | {avg:F1} | {best} | {pass}% | {wall:F1} |");
        }
        sb.AppendLine();

        // Per-task breakdown (latest only)
        var latest = all.GroupBy(r => (r.Model, r.TaskId))
                        .Select(g => g.OrderByDescending(r => r.RunAt).First())
                        .ToList();

        sb.AppendLine("## Latest Run by Model × Task");
        sb.AppendLine();
        sb.AppendLine("| Model | Task | Tier | Score | Verify | Turns | Wall(s) | PeakSent | MaxCtx | Ctx% | Failure |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var r in latest.OrderBy(r => r.Model).ThenBy(r => r.TaskId))
        {
            var ctxPct = r.MaxContextWindow > 0 ? $"{r.ContextUtilization * 100:F1}%" : "—";
            var maxCtxStr = r.MaxContextWindow > 0 ? $"{r.MaxContextWindow / 1024}K" : "—";
            sb.AppendLine($"| {r.Model} | {r.TaskId} | {r.Tier} | {r.Score}/100 | {(r.VerifyPassed ? "✅" : "❌")} | {r.PromptTurns} | {r.WallTimeMs / 1000.0:F1} | {r.PeakTokensSent} | {maxCtxStr} | {ctxPct} | {r.FailureReason ?? ""} |");
        }

        // Context utilization warnings
        var nearCeiling = latest.Where(r => r.ContextUtilization > 0.7).ToList();
        if (nearCeiling.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("### ⚠ Context near ceiling");
            foreach (var r in nearCeiling)
                sb.AppendLine($"- **{r.Model}** on `{r.TaskId}` used {r.PeakTokensSent} / {r.MaxContextWindow} tokens ({r.ContextUtilization * 100:F0}%). Likely failure mode if task grows.");
        }

        File.WriteAllText(LedgerPath, sb.ToString());
    }
}
