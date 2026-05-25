# OllamaModelBench — Execution Plan

_Drafted: 2026-05-24 UTC by Mike (Alienware, RTX 5080 16GB, Windows 11)_

## 0. State today

- **App:** OllamaModelBench (.NET 10 C# console + xUnit tests). 10 models scored 0–10 on chat, code, tool calling, instruction following, Hello World app+tests build & run.
- **Hosting:** Ollama, single-user.
- **Models in pool:** mistral:7b, llava:7b, gemma4:8b, gemma4:26b, qwen3:14b, qwen3:30b, phi4:14b, qwen2.5:14b, qwen2.5-coder:14b, glm-4.7-flash:30b.
- **Top score:** 8/10 (4-way tie last run: gemma4:26b, gemma4:8b, glm-4.7-flash, mistral). Run-to-run variance ≈ 2 points — scores aren't pinned (no temp/seed control).
- **Known limits:** single-shot only, no agentic eval; Ollama's wrapper adds ~5–10% latency vs raw llama.cpp; 30B Q4 spills VRAM and crawls.

---

## 1. Three axes to expand

| Axis | Why it matters | Current | Target |
|---|---|---|---|
| **Models** | Coverage of capabilities (coding, tools, reasoning, multimodal) | 10 | 22 (add 12) |
| **Hosting** | Throughput, fits more models in VRAM, supports concurrent eval runs | Ollama | llama-server primary; TabbyAPI+ExLlamaV3 for speed runs |
| **Harness** | Single-shot prompts only test "can it spit code"; real test is "can it ship working code under feedback" | inline prompts | aider (primary) + opencode (secondary) wrapping multi-turn tasks |

---

## 2. Model expansion (add 12 to existing 10 = 22 total)

Ordered by priority. Pull and add to existing test pool incrementally.

### Tier 1 — biggest capability gaps (add first)

| Model | Tag | VRAM Q4 | Why |
|---|---|---|---|
| qwen3-coder:30b-a3b | `ollama pull qwen3-coder:30b-a3b-q4_K_M` | ~17–18GB (MoE, 3.3B active, runs fast on partial spill) | Current SOTA open coder. 256K context. Built for agentic loops. No mandatory think tokens. |
| gpt-oss:20b | `ollama pull gpt-oss:20b` | ~13.7GB (native MXFP4) | OpenAI's open release. Native function calling + python tool + structured outputs. Has `reasoning_effort` knob. |
| devstral-small-2:24b | `ollama pull devstral-small-2:24b` | ~14GB | Mistral + All Hands AI, tuned for SWE-Bench / agentic loops. Best fit for our aider Tier-A eval. |

### Tier 2 — tool-use diversity (pair with Hermes-4 in tool bench)

| Model | Source | VRAM | Why |
|---|---|---|---|
| mistral-small3.2:24b | `ollama pull mistral-small3.2:24b` | ~14GB | Fixed 3.1 repetition bug, much better function-call reliability. Vision capable. |
| granite4.1:8b | `ollama pull granite4:8b` | ~5GB | IBM, smallest model that does function-calling reliably. Fast tool router candidate. |
| hermes-4:14b | HF `NousResearch/Hermes-4-14B` (sideload GGUF via `ollama create`) | ~9GB | Best non-OpenAI tool-loop reliability at this size. Toggleable think mode. |

### Tier 3 — reasoning & specialists

| Model | Tag | VRAM | Why |
|---|---|---|---|
| deepseek-r1-distill-qwen:14b | `ollama pull deepseek-r1:14b` | ~9GB | Math/logic monster. **Quirks:** no system prompt, temp 0.6, `num_ctx ≥ 16384`, strip `<think>` tags. |
| qwq:32b | `ollama pull qwq:32b` (use Q4_K_S) | ~17GB | Pure reasoning from Qwen team, different lineage than R1. |
| deepseek-coder-v2:16b | `ollama pull deepseek-coder-v2:16b` | ~10GB | Coding diversity (non-Qwen lineage). |
| granite4.1:30b | `ollama pull granite4:30b` (or HF for Q4_K_S) | ~16–18GB | Enterprise-tuned for JSON/function-calling. |

### Tier 4 — multimodal + lightweight (round out the matrix)

| Model | Tag | VRAM | Why |
|---|---|---|---|
| qwen2.5vl:7b | `ollama pull qwen2.5vl:7b` | ~6GB | Big jump over llava:7b on OCR, charts, documents. |
| phi4-mini:3.8b | `ollama pull phi4-mini:3.8b` | ~2.5GB | Strong reasoning per byte. Latency-tier slot. |

**Skip for now:** Llama 4 Scout (109B MoE, 55GB Q4 — needs CPU offload, not real-time). InternVL 2.5 8B (redundant with qwen2.5vl).

---

## 3. Hosting migration

### Primary: llama-server (`llama.cpp` standalone)

**Why:** drop-in replacement, reuses existing Ollama GGUFs (no re-download), 5–10% faster, OpenAI-compatible `/v1/chat/completions`, supports `--jinja` for tool calling and `--parallel` for continuous batching. Setup difficulty: 1/5.

**Install:**
```powershell
# Download llama-bXXXX-bin-win-cuda-12.8-x64.zip from
# https://github.com/ggml-org/llama.cpp/releases
# CUDA 12.8 is the Blackwell sweet spot; CUDA 13.x crashes MMQ on sm_120.
```

**Run a model (reuses existing Ollama blob):**
```powershell
$model = "$env:USERPROFILE\.ollama\models\blobs\sha256-<blob>"
.\llama-server.exe -m $model -ngl 99 -c 8192 --jinja --parallel 4 --host 0.0.0.0 --port 8080
```

**Bench adapter:** add a `LlamaCppRunner : IOllamaRunner` to OllamaModelBench that hits `/v1/chat/completions` instead of Ollama's `/api/generate`. Both runners produce the same `GenerateResponse` / `ChatResponse`.

### Secondary: TabbyAPI + ExLlamaV3 (for speed-mode runs)

**Why:** fastest single-user INT4 engine on consumer NVIDIA. 30–50% faster than Ollama on 14B per published benchmarks. Cost: re-download every model in EXL3 format (turboderp / bartowski on HF).

**Install (1 hour):**
```powershell
git clone https://github.com/theroyallab/tabbyAPI
cd tabbyAPI
.\start.bat   # pick CUDA 12.8
```

**When to use:** the "fast" lane of the bench — same prompts, same scoring, different engine. Compare tok/s and total wall time between Ollama, llama-server, and TabbyAPI for the same models.

### Skip

- **vLLM** — Blackwell sm_120 wheels still broken on Windows. Requires WSL2 + source build. Single-user gain doesn't justify it.
- **TensorRT-LLM** — WSL2-only, missing FMHA cubins for SM120. Massive engineering cost.
- **MLC-LLM, SGLang, LMDeploy, KoboldCpp** — niche or no Windows Blackwell story.
- **LM Studio** — same llama.cpp core, slower due to GUI overhead. Use raw `llama-server` instead.

---

## 4. Agentic harness — separates "spits code" from "ships code"

### Primary: aider (`--message --yes-always` mode)

**Why:** Apache-2.0, mature scripting mode, **text-parsed edit blocks** (SEARCH/REPLACE) — does NOT require valid `tool_calls`, so weak local models that fail opencode still get measured. Auto-sets Ollama context. Published polyglot leaderboard methodology to compare against.

**Install:**
```powershell
pip install aider-install
aider-install
```

**Headless invocation pattern:**
```powershell
aider --model ollama_chat/$model --yes-always --message-file task.md `
      --no-auto-commits --map-tokens 0 --exit
```

### Secondary: opencode `run`

**Why:** modern tool_calls path. Running both aider and opencode on the same task tells us: "model X can code but can't tool" vs "can't code at all" — that's a useful capability split.

**Install:** `npm i -g opencode-ai`

### Skip

- **OpenHands** — Docker-heavy on Windows, their own docs flag local-model reliability issues.
- **plandex** — self-hosted server overhead.
- **goose** — recipes are nice but no extra signal beyond opencode for our purposes.
- **cline** — VS Code coupling makes headless less proven.
- **sweep** — abandoned for this use case.

### Eval task ladder (run all three per model)

| Tier | Task | Source | Score weight |
|---|---|---|---|
| **A** | 10–20 problems from aider polyglot benchmark (Exercism stubs + hidden tests) | `Aider-AI/polyglot-benchmark` | 60% |
| **B** | C# CSV-parser-with-xUnit, scaled from current Hello World test (read CSV path arg, print top-3 by score, tests cover empty file + malformed row + ties) | Custom, fits OllamaModelBench | 30% |
| **C** | Multi-file refactor (extract `Parser` from `Program.cs` with DI) | Custom | 10% — frontier separator |

### Scoring rubric (0–100 per task)
- 60 pts: final verify command exits 0
- 20 pts: passed on iteration ≤ 2 (efficiency)
- 10 pts: no syntax/compile errors in any intermediate iteration
- 10 pts: edit-format adherence (aider reports it; opencode = "did it ever emit malformed tool_call")

Track separately: wall-time, tokens consumed, iterations used.

### Architecture

**Run the harness on Alienware** (same box as Ollama / llama-server). Reasons:
- Network isn't a latency variable
- File I/O and `dotnet test` stay local
- Aider/opencode are lightweight processes that don't fight Ollama for GPU

**Offload only orchestration to a Pi** (eventually): SSH-trigger runs, slurp JSON results into a SQLite/dashboard. Same pattern as existing gpu-monitor cron.

**Anti-pattern to avoid:** running aider on Pi pointing at Alienware Ollama. You'd be benchmarking the Pi's CPU, not the model.

---

## 5. Permutation matrix

Full grid is 22 models × 3 hosts × 2 harnesses × 3 task tiers = **396 cells**. Don't run the whole thing. Tier the work:

### Phase 1 — Baseline expansion (current bench, more models)
| Models | Hosts | Harness | Cells |
|---|---|---|---|
| All 22 | Ollama | Inline (current single-shot) | 22 |

### Phase 2 — Hosting comparison (subset of models that score ≥6 in Phase 1)
| Models | Hosts | Harness | Cells |
|---|---|---|---|
| Top 8 from Phase 1 | Ollama, llama-server, TabbyAPI/EXL3 | Inline single-shot | 24 |

Goal: prove the speed delta and confirm scores don't regress on engine swap.

### Phase 3 — Agentic eval (subset that score ≥7 in Phase 1)
| Models | Hosts | Harness | Tasks | Cells |
|---|---|---|---|---|
| Top 6 from Phase 1 | Whichever wins Phase 2 | aider, opencode | A (10 polyglot probs), B, C | 6 × 2 × 12 = 144 cells, ~6–10 hrs |

Run Phase 3 overnight. Most signal-rich phase.

### Phase 4 — Continuous (after the above)
- Re-run Phase 1 weekly to catch model updates / Ollama updates / llama.cpp updates
- Phase 3 re-run only when a new top-tier model is added

---

## 6. Implementation milestones

| # | Deliverable | Effort | Blocking |
|---|---|---|---|
| M1 | Pin temp/seed in OllamaModelBench so scores stop bouncing run-to-run (Phase 1 prereq) | 1 hr | none |
| M2 | Pull all 12 new models, run Phase 1 baseline | 2 hrs (download) + 30 min (bench) | M1 |
| M3 | Install `llama-server`, add `LlamaCppRunner` to OllamaModelBench, prove parity on 3 models | 2 hrs | M2 |
| M4 | Run Phase 2 hosting comparison | 1 hr | M3 |
| M5 | Install aider, write `AgenticRunner` wrapper, port Tier-B task (C# CSV parser + xUnit) into the bench | 4 hrs | M2 |
| M6 | Pull aider polyglot benchmark, wire Tier-A | 2 hrs | M5 |
| M7 | Run Phase 3 agentic eval overnight | 8 hrs (unattended) | M5, M6 |
| M8 | Update RESULTS.md ledger format to handle the new dimensions (host + harness columns) | 1 hr | M3, M5 |

Total active work: ~14 hrs across milestones, plus ~10 hrs unattended download/eval time.

---

## 7. Success criteria

- **Per phase:**
  - P1: 22 models scored, ledger updated, no harness crashes.
  - P2: at least one engine ≥ 20% faster than Ollama on identical model+prompt; score parity within ±1 point.
  - P3: at least one model scores ≥ 80/100 on Tier-A agentic eval — proves we can drive a real coding loop with local models.
- **Overall:** identify the **best (model, host, harness)** triple for two use cases: (a) interactive chat/code, (b) headless agentic coding. Document in `RESULTS.md`.

---

## 8. Risks & unknowns

| Risk | Mitigation |
|---|---|
| Blackwell support gaps in llama.cpp CUDA 12.8 builds | Validate each pulled GGUF runs before adding to matrix. Fallback: keep Ollama as ground truth. |
| qwen3 / deepseek-r1 think-mode quirks break aider | Per-model config map in `AgenticRunner` (temp, num_ctx, think flag, system-prompt rules). |
| 30B models OOM during aider iteration | Cap context at 8K for 30B agentic runs; fall back to Q4_K_S quants. |
| Aider polyglot tests download is large (~500MB+) | One-time pull; pin commit hash; mirror locally. |
| Eval non-determinism | Pin seed (where supported), temp=0.0 for all runs, median-of-3 for headline numbers. |

---

## 9. Out of scope (called out so we don't drift)

- Distributed inference across multiple GPUs (only one 5080).
- Speculative decoding (interesting but tangential; revisit after Phase 3).
- Fine-tuning / LoRA serving (different lane).
- Web UI for results (RESULTS.md ledger is sufficient until proven otherwise).

---

## 10. Reference links

**Models:**
- [Ollama qwen3-coder:30b](https://ollama.com/library/qwen3-coder:30b)
- [Ollama gpt-oss blog](https://ollama.com/blog/gpt-oss)
- [Ollama devstral-small-2](https://ollama.com/library/devstral-small-2)
- [Granite 4.1 family](https://research.ibm.com/blog/granite-4-1-ai-foundation-models)
- [Hermes 4 docs](https://fast.io/resources/hermes-llm/)

**Hosting:**
- [llama.cpp releases (CUDA 12.8 Win builds)](https://github.com/ggml-org/llama.cpp/releases)
- [llama.cpp function calling docs](https://github.com/ggml-org/llama.cpp/blob/master/docs/function-calling.md)
- [NVIDIA Blackwell software migration guide](https://forums.developer.nvidia.com/t/software-migration-guide-for-nvidia-blackwell-rtx-gpus-a-guide-to-cuda-12-8-pytorch-tensorrt-and-llama-cpp/321330)
- [TabbyAPI getting started](https://github.com/theroyallab/tabbyAPI/wiki/01.-Getting-Started)
- [ExLlamaV3](https://github.com/turboderp-org/exllamav3)

**Harnesses:**
- [aider scripting](https://aider.chat/docs/scripting.html)
- [aider Ollama integration](https://aider.chat/docs/llms/ollama.html)
- [aider polyglot benchmark](https://github.com/Aider-AI/polyglot-benchmark)
- [opencode CLI](https://opencode.ai/docs/cli/)
- [opencode providers (OpenAI-compatible)](https://opencode.ai/docs/providers/)
