# OllamaModelBench — Results Ledger

_Last updated: 2026-05-25 12:50 UTC — 22 run(s) on record_

## Latest Run

**2026-05-25 12:26 UTC** · engine: `ollama`

| Model | Engine | Score | Chat | Code | Tool | Instruct | HApp | HTests | Think | ChatMs | CodeMs | HelloMs |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| gemma4:latest | ollama | 10/10 | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | no | 9481 | 15936 | 29990 |
| devstral:latest | ollama | 9/10 | ✅ | ✅ | ✅ | ❌ | ✅ | ✅ | no | 19899 | 20286 | 52250 |
| glm-4.7-flash:latest | ollama | 9/10 | ✅ | ✅ | ✅ | ❌ | ✅ | ✅ | no | 8755 | 23945 | 61821 |
| qwen3.5:27b | ollama | 9/10 | ✅ | ✅ | ✅ | ❌ | ✅ | ✅ | no | 24764 | 7606 | 39065 |
| gemma4:26b | ollama | 8/10 | ✅ | ❌ | ✅ | ✅ | ✅ | ✅ | no | 12310 | 16471 | 33224 |
| granite4:32b-a9b-h | ollama | 8/10 | ✅ | ✅ | ✅ | ✅ | ✅ | ❌ | no | 20456 | 3281 | 39579 |
| qwen2.5:14b | ollama | 8/10 | ✅ | ✅ | ✅ | ✅ | ✅ | ❌ | no | 6019 | 488 | 12664 |
| deepseek-r1:14b | ollama | 7/10 | ✅ | ✅ | ❌ | ❌ | ✅ | ✅ | no | 9944 | 7386 | 15860 |
| hermes3:latest | ollama | 7/10 | ✅ | ✅ | ✅ | ❌ | ✅ | ❌ | no | 3278 | 326 | 8665 |
| mistral-small3.2:24b | ollama | 7/10 | ✅ | ✅ | ✅ | ❌ | ✅ | ❌ | no | 12039 | 3216 | 20114 |
| qwen2.5vl:7b | ollama | 7/10 | ✅ | ✅ | ❌ | ❌ | ✅ | ✅ | no | 5885 | 876 | 10062 |
| qwen3-coder:30b | ollama | 7/10 | ✅ | ✅ | ✅ | ❌ | ✅ | ❌ | no | 9694 | 2213 | 10058 |
| qwen3:14b | ollama | 7/10 | ✅ | ✅ | ✅ | ❌ | ✅ | ❌ | no | 3881 | 514 | 7142 |
| cogito:14b | ollama | 6/10 | ✅ | ✅ | ✅ | ✅ | ❌ | ❌ | no | 7651 | 18100 | 6158 |
| magistral:24b | ollama | 6/10 | ✅ | ✅ | ⚠️ text | ❌ | ✅ | ❌ | no | 54481 | 50944 | 17957 |
| mistral:latest | ollama | 6/10 | ✅ | ❌ | ✅ | ✅ | ✅ | ❌ | no | 3328 | 337 | 6655 |
| codestral:22b | ollama | 5/10 | ✅ | ❌ | ❌ | ❌ | ✅ | ✅ | no | 25220 | 21666 | 65577 |
| deepseek-coder-v2:16b | ollama | 5/10 | ✅ | ✅ | ❌ | ❌ | ✅ | ❌ | no | 7145 | 319 | 21885 |
| gpt-oss:20b | ollama | 5/10 | ✅ | ✅ | ✅ | ❌ | ❌ | ❌ | yes | 9148 | 38438 | 81114 |
| llava:7b | ollama | 5/10 | ✅ | ✅ | ❌ | ❌ | ✅ | ❌ | no | 4072 | 308 | 6825 |
| phi4:14b | ollama | 5/10 | ✅ | ❌ | ❌ | ❌ | ✅ | ✅ | no | 6174 | 484 | 8989 |
| qwen2.5-coder:14b | ollama | 4/10 | ✅ | ❌ | ⚠️ text | ❌ | ✅ | ❌ | no | 6036 | 540 | 7191 |
| qwen3:30b | ollama | 3/10 | ✅ | ❌ | ✅ | ❌ | ❌ | ❌ | no | 15130 | 10994 | 41637 |

**Legend:** ✅=pass ❌=fail ⚠️=partial
- Code: pass=compiles+correct, `comp`=compiles but wrong answer
- Tool: pass=proper tool_call, `text`=JSON as text (no structured call), fail=400 rejected
- HApp: Hello World app compiled and printed correct output
- HTests: Model-generated xUnit tests compiled and passed

## Best Score per Model × Engine (all-time)

| Model | ollama |
|---|---|
| codestral:22b | 5/10 |
| cogito:14b | 6/10 |
| deepseek-coder-v2:16b | 5/10 |
| deepseek-r1:14b | 7/10 |
| devstral:latest | 9/10 |
| gemma4:26b | 8/10 |
| gemma4:latest | 10/10 |
| glm-4.7-flash:latest | 9/10 |
| gpt-oss:20b | 5/10 |
| granite4:32b-a9b-h | 8/10 |
| hermes3:latest | 7/10 |
| llava:7b | 5/10 |
| magistral:24b | 6/10 |
| mistral-small3.2:24b | 7/10 |
| mistral:latest | 6/10 |
| phi4:14b | 5/10 |
| qwen2.5-coder:14b | 4/10 |
| qwen2.5:14b | 8/10 |
| qwen2.5vl:7b | 7/10 |
| qwen3-coder:30b | 7/10 |
| qwen3:14b | 7/10 |
| qwen3:30b | 3/10 |
| qwen3.5:27b | 9/10 |

## Score History

| Model | 2026-05-25 12:50 | 2026-05-25 12:48 | 2026-05-25 12:47 | 2026-05-25 12:46 | 2026-05-25 12:45 | 2026-05-25 12:44 | 2026-05-25 12:41 | 2026-05-25 12:40 | 2026-05-25 12:39 | 2026-05-25 12:36 |
|---|---|---|---|---|---|---|---|---|---|---|
| codestral:22b | — | — | — | — | — | — | — | — | — | — |
| cogito:14b | — | — | — | — | — | — | — | — | — | — |
| deepseek-coder-v2:16b | — | — | — | — | — | — | — | — | — | — |
| deepseek-r1:14b | — | — | — | — | — | — | — | — | — | — |
| devstral:latest | — | — | — | — | — | — | — | — | — | — |
| gemma4:26b | — | — | — | — | — | — | — | — | — | — |
| gemma4:latest | — | — | — | — | — | — | — | — | — | — |
| glm-4.7-flash:latest | — | — | — | — | — | — | — | — | — | 9/10 |
| gpt-oss:20b | — | — | — | — | — | — | — | — | 5/10 | — |
| granite4:32b-a9b-h | — | — | — | — | — | — | — | 8/10 | — | — |
| hermes3:latest | — | — | — | — | — | — | — | 7/10 | — | — |
| llava:7b | — | — | — | — | — | — | 5/10 | — | — | — |
| magistral:24b | — | — | — | — | — | 6/10 | — | — | — | — |
| mistral-small3.2:24b | — | — | — | — | 7/10 | — | — | — | — | — |
| mistral:latest | — | — | — | — | 6/10 | — | — | — | — | — |
| phi4:14b | — | — | — | — | 5/10 | — | — | — | — | — |
| qwen2.5-coder:14b | — | — | — | 4/10 | — | — | — | — | — | — |
| qwen2.5:14b | — | — | — | 8/10 | — | — | — | — | — | — |
| qwen2.5vl:7b | — | — | — | 7/10 | — | — | — | — | — | — |
| qwen3-coder:30b | — | — | 7/10 | — | — | — | — | — | — | — |
| qwen3:14b | — | — | 7/10 | — | — | — | — | — | — | — |
| qwen3:30b | — | 3/10 | — | — | — | — | — | — | — | 3/10 |
| qwen3.5:27b | 9/10 | — | — | — | — | — | — | — | 9/10 | — |

## Run Log

- **2026-05-25 12:50 UTC** — 1 models, avg score 9.0/10, top: qwen3.5:27b (9/10)
- **2026-05-25 12:48 UTC** — 1 models, avg score 3.0/10, top: qwen3:30b (3/10)
- **2026-05-25 12:47 UTC** — 2 models, avg score 7.0/10, top: qwen3-coder:30b (7/10)
- **2026-05-25 12:46 UTC** — 3 models, avg score 6.3/10, top: qwen2.5:14b (8/10)
- **2026-05-25 12:45 UTC** — 3 models, avg score 6.0/10, top: mistral-small3.2:24b (7/10)
- **2026-05-25 12:44 UTC** — 1 models, avg score 6.0/10, top: magistral:24b (6/10)
- **2026-05-25 12:41 UTC** — 1 models, avg score 5.0/10, top: llava:7b (5/10)
- **2026-05-25 12:40 UTC** — 2 models, avg score 7.5/10, top: granite4:32b-a9b-h (8/10)
- **2026-05-25 12:39 UTC** — 2 models, avg score 7.0/10, top: qwen3.5:27b (9/10)
- **2026-05-25 12:36 UTC** — 2 models, avg score 6.0/10, top: glm-4.7-flash:latest (9/10)
- **2026-05-25 12:33 UTC** — 3 models, avg score 8.0/10, top: gemma4:latest (10/10)
- **2026-05-25 12:32 UTC** — 2 models, avg score 7.5/10, top: gemma4:26b (8/10)
- **2026-05-25 12:31 UTC** — 2 models, avg score 8.5/10, top: devstral:latest (9/10)
- **2026-05-25 12:30 UTC** — 1 models, avg score 4.0/10, top: qwen2.5-coder:14b (4/10)
- **2026-05-25 12:28 UTC** — 4 models, avg score 5.8/10, top: deepseek-r1:14b (7/10)
- **2026-05-25 12:27 UTC** — 2 models, avg score 6.5/10, top: mistral-small3.2:24b (7/10)
- **2026-05-25 12:26 UTC** — 2 models, avg score 5.5/10, top: magistral:24b (6/10)
- **2026-05-25 12:23 UTC** — 2 models, avg score 6.5/10, top: granite4:32b-a9b-h (8/10)
- **2026-05-25 12:22 UTC** — 1 models, avg score 5.0/10, top: gpt-oss:20b (5/10)
- **2026-05-25 12:21 UTC** — 3 models, avg score 8.3/10, top: gemma4:latest (10/10)
