# Harness Redesign — Findings + Next Bench

_Synthesized from three parallel research agents, 2026-05-24._

## What we learned

The 5-of-6 failure rate on the CSV-parser task was **harness mismatch**, not model incompetence. Three converging findings:

### 1. Edit format is the #1 lever

Aider falls back to `whole` for unknown models — but `ollama_chat/<model>` often skips auto-mapping and sends `diff`, which weak/non-coder models mangle. Reliable formats per model family:

| Format | Models that need it |
|---|---|
| `whole` | gemma4 (all sizes — Gemma family **ignores system prompt**), glm-4.7-flash (46% diff failure rate), qwen2.5, qwen3 non-coder, gpt-oss, phi4, mistral |
| `diff` | qwen3-coder, qwen2.5-coder, devstral, deepseek-coder |

This single fix moves scores more than any model swap.

### 2. Task lived in "Stretch" tier — exactly on the cliff

Published failure-mode research puts agentic capability bands at:

| Tier | Scope | Local-model pass rate |
|---|---|---|
| Smoke | 1 file, ~40 LOC, 1 iter | ~all 14B+ pass |
| **Sweet spot** | **1-2 files, 80-120 LOC, 3-5 iters, ≤4K ctx** | **clean differentiation between models** |
| Stretch | 2-3 files, 150-200 LOC, ≤8 iters | ~1-in-6 (matches our observation) |
| Out of band | 3+ files, >200 LOC | only 70B+ class |

Our 2-project / ~150 LOC / 20-min CSV task sat in Stretch. The 1-in-6 success rate is **statistically right** for that tier — it's high-variance by design.

### 3. Real-world reports converge on a small shortlist

What people actually ship with on 16GB local in 2026:

| Model | Pair with | Daily-driver status |
|---|---|---|
| **devstral:24b** | aider | Consensus #1 for agentic local. Confirmed in our run (70/100). |
| **gpt-oss:20b** | OpenCode | Fast (42 t/s), clean tool calls, but leaves runtime bugs |
| qwen3-coder:30b | aider (with `diff` + Unsloth GGUF) | Documented tool-call format bug fixed only post-Aug-2025. **Our GGUF may be stale.** |
| glm-4.7-flash (REAP IQ3) | OpenCode | "Scope creep" — does more than asked |
| gemma4:8b | NOT for agentic — single-shot/autocomplete only | Strong chat, poor edit-format loops |

## Harness changes shipped this turn

1. **`.aider.model.settings.yml`** dropped in repo root — per-model edit_format, num_ctx, thinking flags. Zero code change to aider, applies automatically on next run.
2. **New `fizzbuzz-plus` sweet-spot task** in TaskLibrary — 1 file, ~30 LOC implementation, 8 test cases. Python (no .NET startup overhead). Fits the documented 14B-30B differentiation band.
3. Kept `csv-parser` (Stretch) and `refactor-parser-di` (Stretch+) for top-candidate confirmation rounds.

## Operational rules going forward

- **For routine ordering:** run sweet-spot task only. Differentiates without confounds.
- **For top-3 confirmation:** add stretch tasks.
- **Cap context at 60% of model max.** Above 80% = start fresh session.
- **Trim test output** in verify_cmd (`--nologo --verbosity quiet`).
- **Refresh GGUFs** for qwen3-coder family — Unsloth ≥ Aug 2025 fixes silent tool-call rejection.
- **Drop gemma4:8b from agentic eval.** Its profile is chat/autocomplete, not multi-file edit loops. Keep it in the basic bench.

## Next bench spec

Round 1 — sweet-spot ordering:
- Models: devstral, gpt-oss:20b, qwen3-coder:30b, qwen2.5-coder:14b, qwen3:14b, mistral
- Task: `fizzbuzz-plus` only
- Per-model config from `.aider.model.settings.yml`
- 5-min wall cap (sweet spot doesn't need 20)
- Total expected wall: ~30-45 min

Round 2 — top-3 confirmation:
- Top 3 from Round 1 only
- Add `csv-parser` (Stretch)
- 15-min cap
- Total: ~45-90 min

Round 3 — frontier separator (optional):
- Top 1 from Round 2
- Add `refactor-parser-di` (Stretch+)
