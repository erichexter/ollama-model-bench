# OllamaModelBench — Agentic Eval Results

_Last updated: 2026-05-25 14:21 UTC — 86 run(s) on record_

Scoring (0-100 per task):
- 60 pts: final verify command exits 0
- 20 pts: passed on iteration ≤ 2
- 10 pts: no syntax/compile errors in intermediates
- 10 pts: edit-format clean (no malformed tool/edit blocks)

## Per-Model Summary

| Model | Tasks Run | Avg Score | Best Score | Pass Rate | Avg Wall(s) |
|---|---|---|---|---|---|
| mistral-small3.2:24b | 6 | 81.7 | 100 | 83% | 149.6 |
| codestral:22b | 4 | 75.0 | 100 | 75% | 137.2 |
| qwen2.5-coder:14b | 8 | 73.8 | 100 | 75% | 215.4 |
| phi4:14b | 4 | 60.0 | 100 | 50% | 102.2 |
| devstral:latest | 17 | 58.2 | 100 | 52% | 262.1 |
| qwen3-coder:30b | 11 | 50.9 | 100 | 45% | 199.0 |
| hermes3:latest | 3 | 46.7 | 100 | 33% | 10.6 |
| cogito:14b | 5 | 46.0 | 100 | 40% | 266.9 |
| granite4:32b-a9b-h | 4 | 32.5 | 100 | 25% | 204.9 |
| deepseek-coder-v2:16b | 2 | 20.0 | 20 | 0% | 57.8 |
| deepseek-r1:14b | 2 | 20.0 | 20 | 0% | 300.8 |
| gemma4:26b | 1 | 20.0 | 20 | 0% | 600.4 |
| gemma4:latest | 2 | 20.0 | 20 | 0% | 900.4 |
| glm-4.7-flash:latest | 2 | 20.0 | 20 | 0% | 352.0 |
| gpt-oss:20b | 3 | 20.0 | 20 | 0% | 300.6 |
| magistral:24b | 1 | 20.0 | 20 | 0% | 268.6 |
| mistral:latest | 3 | 20.0 | 20 | 0% | 25.3 |
| qwen2.5vl:7b | 2 | 20.0 | 20 | 0% | 300.8 |
| qwen3:14b | 3 | 20.0 | 20 | 0% | 300.6 |
| qwen3.5:27b | 2 | 20.0 | 20 | 0% | 300.6 |
| qwen2.5:14b | 1 | 10.0 | 10 | 0% | 91.8 |

## Latest Run by Model × Task

| Model | Task | Tier | Score | Verify | Turns | Wall(s) | PeakSent | MaxCtx | Ctx% | Failure |
|---|---|---|---|---|---|---|---|---|---|---|
| codestral:22b | fizzbuzz-plus | B | 80/100 | ✅ | 3 | 254.6 | 4100 | 32K | 12.5% |  |
| codestral:22b | json-validator | B | 100/100 | ✅ | 1 | 81.6 | 1600 | 32K | 4.9% |  |
| codestral:22b | markdown-to-html | B | 20/100 | ❌ | 0 | 126.9 | 0 | 32K | 0.0% | verify exited 1 |
| codestral:22b | word-freq | B | 100/100 | ✅ | 1 | 85.7 | 1400 | 32K | 4.3% |  |
| cogito:14b | csv-parser | B | 0/100 | ❌ | 4 | 105.1 | 6700 | 128K | 5.1% | verify exited 1 |
| cogito:14b | csv-parser-scaffolded | B | 10/100 | ❌ | 4 | 184.4 | 6500 | 128K | 5.0% | verify exited 1 |
| cogito:14b | fizzbuzz-plus | B | 20/100 | ❌ | 1 | 1020.1 | 0 | — | — | verify exited -1 |
| deepseek-coder-v2:16b | fizzbuzz-plus | B | 20/100 | ❌ | 4 | 58.9 | 4300 | 160K | 2.6% | verify exited 1 |
| deepseek-r1:14b | fizzbuzz-plus | B | 20/100 | ❌ | 0 | 300.7 | 0 | 128K | 0.0% | verify exited 1 |
| devstral:latest | csv-parser | B | 20/100 | ❌ | 1 | 900.2 | 0 | — | — | verify exited 1 |
| devstral:latest | csv-parser-planned | B | 20/100 | ❌ | 1 | 68.6 | 2800 | 128K | 2.1% | verify exited 1 |
| devstral:latest | csv-parser-scaffolded | B | 90/100 | ✅ | 1 | 243.9 | 3100 | 128K | 2.4% |  |
| devstral:latest | fizzbuzz-plus | B | 20/100 | ❌ | 1 | 1020.1 | 0 | — | — | verify exited -1 |
| devstral:latest | json-validator | B | 100/100 | ✅ | 1 | 89.9 | 3200 | 128K | 2.4% |  |
| devstral:latest | markdown-to-html | B | 100/100 | ✅ | 1 | 99.7 | 3000 | 128K | 2.3% |  |
| devstral:latest | word-freq | B | 100/100 | ✅ | 1 | 65.7 | 3000 | 128K | 2.3% |  |
| gemma4:26b | csv-parser | B | 20/100 | ❌ | 0 | 600.4 | 0 | — | — | verify exited 1 |
| gemma4:latest | csv-parser | B | 20/100 | ❌ | 0 | 1200.4 | 0 | — | — | verify exited 1 |
| glm-4.7-flash:latest | csv-parser | B | 20/100 | ❌ | 0 | 103.5 | 0 | — | — | verify exited 1 |
| gpt-oss:20b | fizzbuzz-plus | B | 20/100 | ❌ | 0 | 300.6 | 0 | 128K | 0.0% | verify exited 1 |
| granite4:32b-a9b-h | csv-parser | B | 0/100 | ❌ | 4 | 490.0 | 14000 | 1024K | 1.3% | verify exited 1 |
| granite4:32b-a9b-h | csv-parser-scaffolded | B | 10/100 | ❌ | 4 | 191.8 | 4100 | 1024K | 0.4% | verify exited 1 |
| granite4:32b-a9b-h | fizzbuzz-plus | B | 20/100 | ❌ | 4 | 99.8 | 6100 | 1024K | 0.6% | verify exited 1 |
| hermes3:latest | json-validator | B | 20/100 | ❌ | 0 | 8.9 | 0 | 128K | 0.0% | verify exited 1 |
| hermes3:latest | markdown-to-html | B | 20/100 | ❌ | 2 | 14.3 | 3700 | 128K | 2.8% | verify exited 1 |
| hermes3:latest | word-freq | B | 100/100 | ✅ | 1 | 8.5 | 1200 | 128K | 0.9% |  |
| magistral:24b | fizzbuzz-plus | B | 20/100 | ❌ | 4 | 268.6 | 4600 | 39K | 11.5% | verify exited 1 |
| mistral-small3.2:24b | csv-parser | B | 10/100 | ❌ | 4 | 519.7 | 7500 | 128K | 5.7% | verify exited 1 |
| mistral-small3.2:24b | fizzbuzz-plus | B | 80/100 | ✅ | 4 | 203.2 | 8200 | 128K | 6.3% |  |
| mistral-small3.2:24b | json-validator | B | 100/100 | ✅ | 1 | 51.0 | 1300 | 128K | 1.0% |  |
| mistral-small3.2:24b | markdown-to-html | B | 100/100 | ✅ | 1 | 52.8 | 1100 | 128K | 0.8% |  |
| mistral-small3.2:24b | word-freq | B | 100/100 | ✅ | 1 | 26.0 | 1100 | 128K | 0.8% |  |
| mistral:latest | fizzbuzz-plus | B | 20/100 | ❌ | 1 | 11.3 | 3600 | 32K | 11.0% | verify exited 1 |
| phi4:14b | fizzbuzz-plus | B | 100/100 | ✅ | 2 | 92.2 | 1800 | 16K | 11.0% |  |
| phi4:14b | json-validator | B | 20/100 | ❌ | 4 | 107.8 | 2800 | 16K | 17.1% | verify exited 1 |
| phi4:14b | markdown-to-html | B | 20/100 | ❌ | 4 | 104.8 | 2600 | 16K | 15.9% | verify exited 1 |
| phi4:14b | word-freq | B | 100/100 | ✅ | 2 | 103.9 | 1700 | 16K | 10.4% |  |
| qwen2.5-coder:14b | csv-parser | B | 10/100 | ❌ | 0 | 901.5 | 0 | 32K | 0.0% | verify exited 1 |
| qwen2.5-coder:14b | fizzbuzz-plus | B | 100/100 | ✅ | 2 | 65.3 | 4000 | 32K | 12.2% |  |
| qwen2.5-coder:14b | json-validator | B | 100/100 | ✅ | 1 | 46.2 | 3100 | 32K | 9.5% |  |
| qwen2.5-coder:14b | markdown-to-html | B | 80/100 | ✅ | 3 | 198.6 | 5400 | 32K | 16.5% |  |
| qwen2.5-coder:14b | word-freq | B | 100/100 | ✅ | 2 | 108.4 | 4900 | 32K | 15.0% |  |
| qwen2.5:14b | csv-parser | B | 10/100 | ❌ | 0 | 91.8 | 0 | — | — | verify exited 1 |
| qwen2.5vl:7b | fizzbuzz-plus | B | 20/100 | ❌ | 0 | 300.7 | 0 | 125K | 0.0% | verify exited 1 |
| qwen3-coder:30b | csv-parser | B | 0/100 | ❌ | 4 | 244.9 | 8200 | 256K | 3.1% | verify exited 1 |
| qwen3-coder:30b | csv-parser-planned | B | 10/100 | ❌ | 2 | 78.8 | 3600 | 256K | 1.4% | verify exited 1 |
| qwen3-coder:30b | csv-parser-scaffolded | B | 90/100 | ✅ | 1 | 56.0 | 1200 | 256K | 0.5% |  |
| qwen3-coder:30b | fizzbuzz-plus | B | 20/100 | ❌ | 1 | 1020.0 | 0 | — | — | verify exited -1 |
| qwen3-coder:30b | json-validator | B | 100/100 | ✅ | 1 | 18.0 | 1400 | 256K | 0.5% |  |
| qwen3-coder:30b | markdown-to-html | B | 100/100 | ✅ | 1 | 35.9 | 1200 | 256K | 0.5% |  |
| qwen3-coder:30b | word-freq | B | 100/100 | ✅ | 2 | 30.0 | 1500 | 256K | 0.6% |  |
| qwen3:14b | fizzbuzz-plus | B | 20/100 | ❌ | 0 | 300.6 | 0 | 40K | 0.0% | verify exited 1 |
| qwen3.5:27b | fizzbuzz-plus | B | 20/100 | ❌ | 0 | 300.6 | 0 | 256K | 0.0% | verify exited 1 |
