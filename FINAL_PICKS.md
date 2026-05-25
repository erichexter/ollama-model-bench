# Local Agentic Coding — Final Picks

_After 5 staged experiments (S0–S4) + model-pool expansion, 2026-05-24._

## TL;DR

| Use case | Model | Edit format | Sweet-spot | Stretch |
|---|---|---|---|---|
| **Multi-file C# / .NET work** | `devstral:latest` (24B) | `whole` or `diff` | 100/100 (53s) | **70/100 — only model that ships** |
| **Fastest single-file** | `qwen3-coder:30b` | **`whole` (required)** | 100/100 (**26s**) | 0/100 |
| **Fast + huge context** | `granite4:32b-a9b-h` | `whole` | 100/100 (38s) | 0/100 |
| **Fast + versatile format** | `mistral-small3.2:24b` | `whole` or `diff` | 100/100 (44s) | 10/100 |
| **Smallest VRAM** | `qwen2.5-coder:14b` | `whole` or `diff` | 100/100 (73s) | 10/100 |

**Default: `devstral:latest`.** Confirmed across 7 challengers as the *only* model that ships multi-file work on this hardware, and it doesn't lose on sweet-spot. The four other 100/100 sweet-spot models are excellent for single-file / quick-edit work but all collapse on multi-project tasks.

## Full sweet-spot leaderboard (fizzbuzz-plus, best edit format)

| Rank | Model | Wall | Format | VRAM | Max ctx |
|---|---|---|---|---|---|
| 1 | qwen3-coder:30b | 26s | whole only | ~17GB | 256K |
| 2 | granite4:32b-a9b-h | 38s | whole | ~19GB MoE/9B active | **1M** |
| 3 | mistral-small3.2:24b | 44s | whole or diff | ~15GB | 128K |
| 4 | devstral:latest | 53s | whole or diff | ~14GB | 128K |
| 5 | qwen2.5-coder:14b | 73s | whole or diff | ~9GB | 32K |

## Models that DON'T work for agentic (and why)

| Model | Failure |
|---|---|
| gpt-oss:20b | Thinking-mode burns token budget; both formats time out |
| qwen3:14b | Same thinking-mode issue; `/no_think` prefix only partial fix |
| deepseek-r1:14b | Reasoning model — `<think>` blocks consume budget, aider can't parse buried edits |
| mistral:latest | Not capable enough for the task tier |
| gemma4:8b/26b | Chat-strong, agentic-weak; fail multi-file edit loops |
| glm-4.7-flash | Same — chat-good, agentic-weak |

## How to use

```powershell
# Install (one-time)
ollama pull devstral
pip install aider-install
aider-install

# Drop the per-model config (one-time)
cp OllamaModelBench/.aider.model.settings.yml ~/.aider.model.settings.yml

# Run aider against devstral
aider --model ollama_chat/devstral:latest
```

The `.aider.model.settings.yml` config locks the right edit_format and num_ctx per model — without it scores collapse.

## What didn't work and why

| Model | Why it failed |
|---|---|
| gpt-oss:20b | Both edit formats timed out at 300s. Thinking-mode burns the token budget before useful output. Needs more harness work to disable reasoning. |
| qwen3:14b | Same — thinking mode. `/no_think` prefix in settings didn't fully solve it. |
| mistral:latest | Just not capable enough for the task tier. Failed in 11-36s with malformed edits. |
| gemma4:* | Not tested in S1 — earlier runs showed they pass sweet-spot but fail stretch. Strong for chat, poor for agentic edit loops. |
| glm-4.7-flash | Same as gemma — chat-good, agentic-weak. |
| Architect mode (any pair) | 16GB VRAM can't keep architect + editor co-resident. Every cognitive handoff triggers a model swap costing 30+s. 5-min budget burned at 0 useful turns. Would need ≥32GB to test fairly. |

## Hosting note

llama-server (CUDA 13.1 build, works on RTX 5080) is **4× faster** than Ollama on chat latency. Same scores, much tighter feedback loops. Tool-call format requires `--jinja` tuning per model — Ollama handles this automatically. Keep Ollama for now; revisit llama-server when feedback latency starts mattering more than reliability.

## Key harness facts (do not lose)

1. **edit_format is the #1 lever.** Wrong format = 0/100 even when the model can do the task. Right format = 100/100. Per-model setting is non-negotiable.
2. **qwen3-coder MUST be `whole`.** It emits non-standard tool calls in diff format and aider rejects them silently.
3. **Stay in the sweet-spot tier** (1-2 files, 80-120 LOC, 3-5 iterations) for routine benchmarking. Stretch tier (multi-project C#) is high-variance.
4. **Thinking-mode models** (qwen3, gpt-oss with reasoning_effort) need explicit handling; the `/no_think` prefix helps qwen3 partially but doesn't rescue all cases. gpt-oss reasoning is similarly hostile to short tasks.
5. **Pin `num_ctx`** explicitly per model (32K-64K). Ollama silently truncates to 2K otherwise.

## What's next when adding new models

```powershell
ollama pull <new-model>
# 1. add an entry to .aider.model.settings.yml
# 2. fizzbuzz sweet-spot test:
cd OllamaModelBench/src/OllamaModelBench
dotnet run --configuration Release -- --agentic <new-model> --tasks=fizzbuzz-plus --edit-format=whole
dotnet run --configuration Release -- --agentic <new-model> --tasks=fizzbuzz-plus --edit-format=diff
# 3. if passes sweet-spot in either format, run stretch:
dotnet run --configuration Release -- --agentic <new-model> --tasks=csv-parser --edit-format=<best>
```

Results land in `OllamaModelBench/src/OllamaModelBench/results/AGENTIC_RESULTS.md`.
