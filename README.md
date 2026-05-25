# OllamaModelBench

Benchmarks local Ollama models across five capability dimensions. Scores each model out of 10, tracks results over time, highlights regressions between runs.

## Tests (10 points max)

| # | Test | Points | Method |
|---|---|---|---|
| 1 | **Chat** | 1 | Ask a plain-English question. Pass if response ≥ 30 chars. |
| 2 | **Code compile** | 1 | Ask for a `SumEvens` C# method. Compile with Roslyn. |
| 3 | **Code correct** | 1 | Call compiled method with `[1,2,3,4,5]`, expect `6`. |
| 4 | **Tool call** | 1 | Send `get_current_time` schema + Tokyo prompt. Pass if HTTP 200. |
| 5 | **Tool valid** | 1 | Tool response must have `function.name == "get_current_time"`. |
| 6 | **Instruction follow** | 1 | "Reply with exactly three words." Word count must == 3. |
| 7 | **Hello app compiles** | 1 | Model generates a `Greeter` console app. Build with `dotnet build`. |
| 8 | **Hello app output** | 1 | `dotnet run` output contains `"Hello, World!"`. |
| 9 | **Hello tests compile** | 1 | Model generates xUnit tests. Build with `dotnet build`. |
| 10 | **Hello tests pass** | 1 | `dotnet test` exits 0. |

## Outputs

| File | Contents |
|---|---|
| `results/RESULTS.md` | Human-readable ledger — latest run, score history, run log |
| `results/model-results.json` | Raw JSON — all runs, all models, all fields |

## Run

```powershell
cd src\OllamaModelBench
dotnet run --configuration Release
```

Optional: `--url=http://other-host:11434` to target a remote Ollama instance.

## Test

```powershell
cd ..\..
dotnet test --configuration Release
```

## Notes

- `qwen3` models require `think: false` in the API call — the scorer handles this automatically via the think-mode detection in the instruction test.
- Models containing `embed` in their name are skipped.
- Each model is unloaded from VRAM between tests to prevent OOM on 16GB GPU.
- The Hello World test spins up real `dotnet new` projects in `%TEMP%` and deletes them after.
