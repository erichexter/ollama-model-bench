namespace OllamaModelBench.AgenticEval;

/// <summary>
/// Orchestrator: drives a list of (model, task) pairs through AiderRunner sequentially,
/// persists results, and writes the ledger.
/// </summary>
public static class AgenticDriver
{
    public static async Task<int> RunAsync(IReadOnlyList<string> models, IReadOnlyList<AgenticTask> tasks,
                                            string? editFormat = null, string? architectModel = null)
    {
        // 5min cap for sweet-spot, 15min for stretch tasks (multi-file C# is heavier)
        var hasStretch = tasks.Any(t => t.Id is "csv-parser" or "csv-parser-scaffolded" or "csv-parser-planned" or "csv-parser-pi" or "refactor-parser-di");
        var timeoutSec = hasStretch ? 900 : 300;
        var runner = new AiderRunner(taskTimeoutSec: timeoutSec, editFormatOverride: editFormat, architectModel: architectModel);
        var store  = new AgenticResultStore();

        Console.WriteLine($"AgenticDriver — {models.Count} models × {tasks.Count} tasks = {models.Count * tasks.Count} runs");
        Console.WriteLine($"Models: {string.Join(", ", models)}");
        Console.WriteLine($"Tasks : {string.Join(", ", tasks.Select(t => t.Id))}");
        if (editFormat is not null) Console.WriteLine($"Edit format: {editFormat} (override)");
        if (architectModel is not null) Console.WriteLine($"Architect: {architectModel} (editor = per-task model)");
        Console.WriteLine();

        var results = new List<AgenticResult>();
        var totalStart = DateTime.UtcNow;

        foreach (var model in models)
        {
            Console.WriteLine($"=== {model} ===");
            foreach (var task in tasks)
            {
                Console.Write($"  [{task.Id}] ");
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var result = await runner.RunAsync(model, task);
                sw.Stop();
                result = result with { EditFormat = editFormat };
                results.Add(result);
                var ctxPct  = result.MaxContextWindow > 0 ? $" ctx={result.ContextUtilization * 100:F0}%({result.PeakTokensSent}/{result.MaxContextWindow / 1024}K)" : "";
                Console.WriteLine($"score={result.Score}/100  verify={(result.VerifyPassed ? "PASS" : "FAIL")}  turns={result.PromptTurns}  wall={result.WallTimeMs / 1000}s{ctxPct}");

                // Persist incrementally so a crash doesn't lose results
                store.Append([result]);
                store.WriteLedger();
            }
            Console.WriteLine();
        }

        var totalSecs = (DateTime.UtcNow - totalStart).TotalSeconds;
        Console.WriteLine($"Total wall: {totalSecs:F0}s ({totalSecs / 60:F1} min)");
        Console.WriteLine($"Results saved to results/agentic-results.json");
        Console.WriteLine($"Ledger at results/AGENTIC_RESULTS.md");

        return 0;
    }
}
