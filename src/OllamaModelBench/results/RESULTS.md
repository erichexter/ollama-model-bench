# OllamaModelBench — Results Ledger

_Last updated: 2026-05-25 13:52 UTC — 43 run(s) on record_

## Latest Run

**2026-05-25 13:40 UTC** · engine: `ollama`

| Model | Engine | Score | Chat | Code | Tool | Instruct | HApp | HTests | Think | ChatMs | CodeMs | HelloMs |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| gemma4:latest | ollama | 12/10 ▲2 | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | no | 6918 | 603 | 8654 |
| devstral:latest | ollama | 11/10 ▲2 | ✅ | ✅ | ✅ | ❌ | ✅ | ✅ | no | 16875 | 3246 | 18977 |
| gemma4:26b | ollama | 11/10 ▲3 | ✅ | ❌ | ✅ | ✅ | ✅ | ✅ | no | 11029 | 3255 | 13476 |
| qwen3.5:27b | ollama | 11/10 ▲2 | ✅ | ✅ | ✅ | ❌ | ✅ | ✅ | no | 24810 | 7222 | 37382 |
| deepseek-r1:14b | ollama | 10/10 ▲3 | ✅ | ✅ | ❌ | ❌ | ✅ | ✅ | no | 6286 | 561 | 8563 |
| glm-4.7-flash:latest | ollama | 10/10 ▲3 | ✅ | ✅ | ✅ | ❌ | ✅ | ❌ | no | 8843 | 2531 | 10625 |
| granite4:32b-a9b-h | ollama | 10/10 ▲2 | ✅ | ✅ | ✅ | ✅ | ✅ | ❌ | no | 20885 | 3125 | 17326 |
| qwen2.5:14b | ollama | 10/10 ▲2 | ✅ | ✅ | ✅ | ✅ | ✅ | ❌ | no | 6221 | 475 | 7514 |
| qwen2.5vl:7b | ollama | 10/10 ▲3 | ✅ | ✅ | ❌ | ❌ | ✅ | ✅ | no | 5783 | 863 | 10055 |
| qwen3-coder:30b | ollama | 10/10 ▲3 | ✅ | ✅ | ✅ | ❌ | ✅ | ❌ | no | 9948 | 2143 | 10059 |
| qwen3:14b | ollama | 10/10 ▲3 | ✅ | ✅ | ✅ | ❌ | ✅ | ❌ | no | 3876 | 523 | 7232 |
| cogito:14b | ollama | 9/10 ▲3 | ✅ | ✅ | ✅ | ✅ | ❌ | ❌ | no | 6447 | 438 | 5920 |
| hermes3:latest | ollama | 9/10 ▲2 | ✅ | ✅ | ✅ | ❌ | ✅ | ❌ | no | 3756 | 280 | 6297 |
| mistral-small3.2:24b | ollama | 9/10 ▲2 | ✅ | ✅ | ✅ | ❌ | ✅ | ❌ | no | 12169 | 3228 | 15748 |
| mistral:latest | ollama | 8/10 ▲2 | ✅ | ❌ | ✅ | ✅ | ✅ | ❌ | no | 3335 | 323 | 6616 |
| codestral:22b | ollama | 7/10 ▲2 | ✅ | ❌ | ❌ | ❌ | ✅ | ✅ | no | 17182 | 2427 | 23066 |
| deepseek-coder-v2:16b | ollama | 7/10 ▲2 | ✅ | ✅ | ❌ | ❌ | ✅ | ❌ | no | 6516 | 298 | 6390 |
| llava:7b | ollama | 7/10 ▲2 | ✅ | ✅ | ❌ | ❌ | ✅ | ❌ | no | 4045 | 292 | 6471 |
| magistral:24b | ollama | 7/10 ▲1 | ✅ | ✅ | ⚠️ text | ❌ | ✅ | ❌ | no | 22802 | 11568 | 16405 |
| gpt-oss:20b | ollama | 6/10 ▲1 | ✅ | ✅ | ✅ | ❌ | ❌ | ❌ | yes | 8751 | 8915 | 22237 |
| phi4:14b | ollama | 6/10 ▲1 | ✅ | ❌ | ❌ | ❌ | ✅ | ✅ | no | 6415 | 466 | 9039 |
| qwen2.5-coder:14b | ollama | 6/10 ▲2 | ✅ | ❌ | ⚠️ text | ❌ | ✅ | ❌ | no | 5989 | 529 | 7230 |
| qwen3:30b | ollama | 3/10 | ✅ | ❌ | ✅ | ❌ | ❌ | ❌ | no | 14866 | 10749 | 36829 |

**Legend:** ✅=pass ❌=fail ⚠️=partial
- Code: pass=compiles+correct, `comp`=compiles but wrong answer
- Tool: pass=proper tool_call, `text`=JSON as text (no structured call), fail=400 rejected
- HApp: Hello World app compiled and printed correct output
- HTests: Model-generated xUnit tests compiled and passed

## Best Score per Model × Engine (all-time)

| Model | llamacpp | ollama |
|---|---|---|
| codestral:22b | — | 7/10 |
| cogito:14b | — | 9/10 |
| deepseek-coder-v2:16b | — | 7/10 |
| deepseek-r1:14b | — | 10/10 |
| devstral:latest | — | 11/10 |
| gemma4:26b | — | 11/10 |
| gemma4:latest | — | 12/10 |
| glm-4.7-flash:latest | — | 10/10 |
| gpt-oss:20b | — | 6/10 |
| granite4:32b-a9b-h | — | 10/10 |
| hermes3:latest | — | 9/10 |
| llava:7b | — | 7/10 |
| magistral:24b | — | 7/10 |
| mistral-small3.2:24b | — | 9/10 |
| mistral-test | 5/10 | — |
| mistral:latest | — | 8/10 |
| phi4:14b | — | 7/10 |
| qwen2.5-coder:14b | — | 6/10 |
| qwen2.5:14b | — | 10/10 |
| qwen2.5vl:7b | — | 10/10 |
| qwen3-coder:30b | — | 10/10 |
| qwen3:14b | — | 10/10 |
| qwen3:30b | — | 3/10 |
| qwen3.5:27b | — | 11/10 |

## Score History

| Model | 2026-05-25 13:52 | 2026-05-25 13:51 | 2026-05-25 13:49 | 2026-05-25 13:48 | 2026-05-25 13:47 | 2026-05-25 13:45 | 2026-05-25 13:44 | 2026-05-25 13:43 | 2026-05-25 13:42 | 2026-05-25 13:41 |
|---|---|---|---|---|---|---|---|---|---|---|
| codestral:22b | — | — | — | — | — | — | — | — | — | — |
| cogito:14b | — | — | — | — | — | — | — | — | — | — |
| deepseek-coder-v2:16b | — | — | — | — | — | — | — | — | — | 7/10 |
| deepseek-r1:14b | — | — | — | — | — | — | — | — | — | 10/10 |
| devstral:latest | — | — | — | — | — | — | — | — | 11/10 | — |
| gemma4:26b | — | — | — | — | — | — | — | — | 11/10 | — |
| gemma4:latest | — | — | — | — | — | — | — | 12/10 | — | — |
| glm-4.7-flash:latest | — | — | — | — | — | — | — | 10/10 | — | — |
| gpt-oss:20b | — | — | — | — | — | — | 6/10 | — | — | — |
| granite4:32b-a9b-h | — | — | — | — | — | 10/10 | — | — | — | — |
| hermes3:latest | — | — | — | — | — | 9/10 | — | — | — | — |
| llava:7b | — | — | — | — | — | 7/10 | — | — | — | — |
| magistral:24b | — | — | — | — | 7/10 | — | — | — | — | — |
| mistral-small3.2:24b | — | — | — | — | 9/10 | — | — | — | — | — |
| mistral-test | — | — | — | — | — | — | — | — | — | — |
| mistral:latest | — | — | — | — | 8/10 | — | — | — | — | — |
| phi4:14b | — | — | — | 6/10 | — | — | — | — | — | — |
| qwen2.5-coder:14b | — | — | — | 6/10 | — | — | — | — | — | — |
| qwen2.5:14b | — | — | — | 10/10 | — | — | — | — | — | — |
| qwen2.5vl:7b | — | — | 10/10 | — | — | — | — | — | — | — |
| qwen3-coder:30b | — | — | 10/10 | — | — | — | — | — | — | — |
| qwen3:14b | — | — | 10/10 | — | — | — | — | — | — | — |
| qwen3:30b | — | 3/10 | — | — | — | — | — | — | — | — |
| qwen3.5:27b | 11/10 | — | — | — | — | — | — | — | — | — |

## Run Log

- **2026-05-25 13:52 UTC** — 1 models, avg score 11.0/10, top: qwen3.5:27b (11/10)
- **2026-05-25 13:51 UTC** — 1 models, avg score 3.0/10, top: qwen3:30b (3/10)
- **2026-05-25 13:49 UTC** — 3 models, avg score 10.0/10, top: qwen2.5vl:7b (10/10)
- **2026-05-25 13:48 UTC** — 3 models, avg score 7.3/10, top: qwen2.5:14b (10/10)
- **2026-05-25 13:47 UTC** — 3 models, avg score 8.0/10, top: mistral-small3.2:24b (9/10)
- **2026-05-25 13:45 UTC** — 3 models, avg score 8.7/10, top: granite4:32b-a9b-h (10/10)
- **2026-05-25 13:44 UTC** — 1 models, avg score 6.0/10, top: gpt-oss:20b (6/10)
- **2026-05-25 13:43 UTC** — 2 models, avg score 11.0/10, top: gemma4:latest (12/10)
- **2026-05-25 13:42 UTC** — 2 models, avg score 11.0/10, top: devstral:latest (11/10)
- **2026-05-25 13:41 UTC** — 2 models, avg score 8.5/10, top: deepseek-r1:14b (10/10)
- **2026-05-25 13:40 UTC** — 2 models, avg score 8.0/10, top: cogito:14b (9/10)
- **2026-05-25 13:03 UTC** — 1 models, avg score 9.0/10, top: qwen3.5:27b (9/10)
- **2026-05-25 13:01 UTC** — 1 models, avg score 3.0/10, top: qwen3:30b (3/10)
- **2026-05-25 13:00 UTC** — 2 models, avg score 7.0/10, top: qwen3-coder:30b (7/10)
- **2026-05-25 12:59 UTC** — 2 models, avg score 7.5/10, top: qwen2.5:14b (8/10)
- **2026-05-25 12:58 UTC** — 4 models, avg score 5.5/10, top: mistral-small3.2:24b (7/10)
- **2026-05-25 12:57 UTC** — 1 models, avg score 6.0/10, top: magistral:24b (6/10)
- **2026-05-25 12:56 UTC** — 1 models, avg score 5.0/10, top: llava:7b (5/10)
- **2026-05-25 12:55 UTC** — 2 models, avg score 7.5/10, top: granite4:32b-a9b-h (8/10)
- **2026-05-25 12:54 UTC** — 1 models, avg score 5.0/10, top: gpt-oss:20b (5/10)
