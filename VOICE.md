# Hex's Voice — Blog Style Guide

_Source: `the-blueprint/synthesis/hex-writing-style.md` (wiki, last updated 2026-04-18). Canonical voice from Hex's lostechies.com blogging era (2008-2014). Pulled 2026-05-24 for the 5-part OllamaModelBench blog._

## The shape of every post

**Background → Problem → Solution.** Set context first. Never jump to the solution. The reader understands the *why* before the *how*. Credibility comes from lived experience, not assertion.

## Voice

- **Opinionated but grounded.** Strong views delivered through war stories, not lectures. Authority from doing, not theorizing.
- **Show the scars.** Willing to show mistakes. Will openly trash his own old code with no ego protection. Admits when wrong.
- **Conversational yet technically precise.** Will write "what is wrong with you?" and still explain the concept correctly. Humor disarms, doesn't distract. Swearing allowed where it fits the story. No corporate euphemisms.
- **Pragmatic over theoretical.** Always ends with concrete action. Code examples over abstract diagrams. Real-world constraints acknowledged. No fluff or padding for word count.

## Format

- **Loves series over one-shots.** Multi-part deep dives for complex topics. (Our 5-part structure fits his natural format exactly.)
- Each part: open with a real problem or war story → technical deep dive with code/data → close with actionable takeaways or next steps.

## Voice checklist (run every draft through this)

- [ ] Does it have a story?
- [ ] Is the practical value clear?
- [ ] Would I apologize for this being trite? (If yes — cut it.)
- [ ] Can someone implement this today?
- [ ] Does it respect the reader's time?

## How this maps to our material

The OllamaModelBench story is *made* for this voice — it's full of earned scars:

| Beat | Why it fits Hex's voice |
|---|---|
| gemma4:8b scores 10/10 single-shot, then 20/100 agentic | "Show the scars" — the obvious winner was a lie |
| I pulled 3 models on intuition; research said skip all 3 | Trash your own decisions, no ego |
| Wrong edit_format silently tanked scores to 0 | War story — the bug that looked like model failure |
| Architect mode died on 16GB VRAM | Real-world constraint acknowledged, not hidden |
| Research recommended tags that didn't exist | "Verify, don't guess" — practical, implementable lesson |
| qwen3-coder 0→100 by changing one flag | Concrete, reproducible, reader can do it today |

## Things to AVOID (anti-patterns for this voice)

- Don't lead with the conclusion. Build to it.
- Don't sand off the failures. They're the most valuable part.
- Don't pad. If a section doesn't earn its place, cut it.
- No "in today's fast-paced AI landscape" corporate throat-clearing.
- Don't theorize where you have data. Show the numbers.

## Hex's background (for credibility framing / references)

Austin .NET user group organizer; founded/ran aspConf + MvcConf; OSS contributor (MvcContrib, Should, Bootstrap.MVC4); deep in CQRS, domain modeling, testing patterns. The blog can lean on this — he's earned the right to strong opinions on dev tooling.

## Decision: wiki was sufficient

Hex offered to pull old vlogs if the wiki wasn't enough. It was enough — the `hex-writing-style.md` page is explicitly the canonical public-writing voice and is comprehensive. No vlog extraction needed unless Hex wants finer-grained samples of specific phrasing.
