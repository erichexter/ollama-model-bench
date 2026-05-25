using OllamaModelBench.AgenticEval;
using OllamaModelBench.Models;
using OllamaModelBench.Reporting;
using OllamaModelBench.Runners;
using OllamaModelBench.Scoring;

// --agentic-smoke <model>  →  run a 1-task agentic smoke against the named model and exit
var smokeIdx = Array.IndexOf(args, "--agentic-smoke");
if (smokeIdx >= 0 && smokeIdx + 1 < args.Length)
    return await AgenticSmoke.RunAsync(args[smokeIdx + 1]);

// --agentic <models> [--tasks=csv-parser,...] [--harness=aider|pi]
//   run full agentic driver across models × tasks
var agenticIdx = Array.IndexOf(args, "--agentic");
if (agenticIdx >= 0 && agenticIdx + 1 < args.Length)
{
    var modelList = args[agenticIdx + 1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    var taskFilter = args.FirstOrDefault(a => a.StartsWith("--tasks="))?[8..]
        ?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        ?? ["csv-parser"];

    var allTasks = new[]
    {
        TaskLibrary.FizzBuzzPlusTaskSweet(),
        TaskLibrary.MarkdownToHtmlTask(),
        TaskLibrary.JsonValidatorTask(),
        TaskLibrary.WordFreqTask(),
        TaskLibrary.CsvParserTaskB(),
        TaskLibrary.CsvParserScaffolded(),
        TaskLibrary.CsvParserPlanned(),
        TaskLibrary.CsvParserPi(),
        TaskLibrary.RefactorTaskC()
    };
    var selected = allTasks.Where(t => taskFilter.Contains(t.Id, StringComparer.OrdinalIgnoreCase)).ToList();

    if (selected.Count == 0)
    {
        Console.WriteLine("No matching tasks. Available: " + string.Join(", ", allTasks.Select(t => t.Id)));
        return 1;
    }

    var harness = args.FirstOrDefault(a => a.StartsWith("--harness="))?[10..] ?? "aider";
    if (harness == "pi")
    {
        var piRunner  = new PiRunner();
        var piStore   = new AgenticResultStore();
        Console.WriteLine($"AgenticDriver (pi harness) — {modelList.Length} models × {selected.Count} tasks");
        Console.WriteLine($"Models: {string.Join(", ", modelList)}");
        Console.WriteLine($"Tasks : {string.Join(", ", selected.Select(t => t.Id))}");
        Console.WriteLine();
        var piResults = new List<AgenticResult>();
        var piStart   = DateTime.UtcNow;
        foreach (var model in modelList)
        {
            Console.WriteLine($"=== {model} ===");
            foreach (var task in selected)
            {
                Console.Write($"  [{task.Id}] ");
                var result = await piRunner.RunAsync(model, task);
                piResults.Add(result);
                Console.WriteLine($"score={result.Score}/100  verify={(result.VerifyPassed ? "PASS" : "FAIL")}  tools={result.PromptTurns}  wall={result.WallTimeMs / 1000}s");
                piStore.Append([result]);
                piStore.WriteLedger();
            }
            Console.WriteLine();
        }
        var piSecs = (DateTime.UtcNow - piStart).TotalSeconds;
        Console.WriteLine($"Total wall: {piSecs:F0}s ({piSecs / 60:F1} min)");
        Console.WriteLine("Results saved to results/agentic-results.json");
        return 0;
    }

    var editFormat = args.FirstOrDefault(a => a.StartsWith("--edit-format="))?[14..];
    var architectModel = args.FirstOrDefault(a => a.StartsWith("--architect="))?[12..];
    return await AgenticDriver.RunAsync(modelList, selected, editFormat, architectModel);
}

var engine = args.FirstOrDefault(a => a.StartsWith("--engine="))?[9..]?.ToLowerInvariant() ?? "ollama";
var url    = args.FirstOrDefault(a => a.StartsWith("--url="))?[6..]
             ?? (engine == "llamacpp" ? "http://localhost:8080" : "http://localhost:11434");
var only   = args.FirstOrDefault(a => a.StartsWith("--only="))?[7..];  // comma-separated model filter

IOllamaRunner runner = engine switch
{
    "llamacpp" => new LlamaCppRunner(url),
    "ollama"   => new OllamaRunner(url),
    _          => throw new ArgumentException($"Unknown engine: {engine}. Use ollama|llamacpp")
};

var scorer = new Scorer(runner);
var store  = new ResultStore();

Console.WriteLine($"OllamaModelBench — {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC");
Console.WriteLine($"Engine: {engine}");
Console.WriteLine($"Target: {url}");
if (only is not null) Console.WriteLine($"Filter: {only}");
Console.WriteLine();

Console.WriteLine("Fetching model list...");
var allModels = await runner.ListModelsAsync();
var models = allModels
    .Where(m => !m.Contains("embed"))
    .Where(m => only is null || only.Split(',').Any(f => m.Contains(f.Trim(), StringComparison.OrdinalIgnoreCase)))
    .OrderBy(m => m)
    .ToList();

if (models.Count == 0)
{
    Console.WriteLine($"No models found. Is {engine} running at {url}?");
    return 1;
}

Console.WriteLine($"Testing {models.Count} models: {string.Join(", ", models)}");
Console.WriteLine();

var runStart = DateTime.UtcNow;
var prior    = store.GetLatestPrior(models, runStart);
var results  = new List<ModelResult>();

foreach (var model in models)
{
    Console.WriteLine($"=== {model} ===");
    var result = await scorer.RunAsync(model, CancellationToken.None);
    results.Add(result with { Engine = engine });
    await runner.UnloadAsync(model);
    await Task.Delay(2000);
}

store.Append(results);
store.WriteLedger(results, prior!);
ConsoleReporter.PrintTable(results, prior!);

Console.WriteLine();
Console.WriteLine($"results/model-results.json  — raw data");
Console.WriteLine($"results/RESULTS.md          — ledger");
return 0;
