# OllamaModelBench — Agentic Eval Results

_Last updated: 2026-05-25 12:44 UTC — 10 run(s) on record_

Scoring (0-100 per task):
- 60 pts: final verify command exits 0
- 20 pts: passed on iteration ≤ 2
- 10 pts: no syntax/compile errors in intermediates
- 10 pts: edit-format clean (no malformed tool/edit blocks)

## Per-Model Summary

| Model | Tasks Run | Avg Score | Best Score | Pass Rate | Avg Wall(s) |
|---|---|---|---|---|---|
| phi4:14b | 1 | 100.0 | 100 | 100% | 185.8 |
| hermes3 | 2 | 55.0 | 100 | 50% | 22.6 |
| devstral:latest | 3 | 40.0 | 80 | 33% | 63.5 |
| qwen3.5:27b | 1 | 20.0 | 20 | 0% | 300.8 |
| qwen3-coder:30b | 3 | 13.3 | 20 | 0% | 208.1 |

## Latest Run by Model × Task

| Model | Task | Tier | Score | Verify | Turns | Wall(s) | PeakSent | MaxCtx | Ctx% | Failure |
|---|---|---|---|---|---|---|---|---|---|---|
| devstral:latest | csv-parser-pi | B | 80/100 | ✅ | 20 | 126.7 | 1700 | — | — |  |
| hermes3 | csv-parser-scaffolded | B | 100/100 | ✅ | 1 | 25.3 | 1200 | 128K | 0.9% |  |
| hermes3 | fizzbuzz-plus | B | 10/100 | ❌ | 1 | 20.0 | 1200 | 128K | 0.9% | verify exited 2 |
| phi4:14b | fizzbuzz-plus | B | 100/100 | ✅ | 2 | 185.8 | 1800 | 16K | 11.0% |  |
| qwen3-coder:30b | csv-parser-pi | B | 10/100 | ❌ | 41 | 415.8 | 4096 | — | — | verify exited 1 after 5 iterations |
| qwen3.5:27b | fizzbuzz-plus | B | 20/100 | ❌ | 0 | 300.8 | 0 | 256K | 0.0% | verify exited 1 |
