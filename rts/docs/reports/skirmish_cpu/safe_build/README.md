<!-- rts/docs/reports/skirmish_cpu/safe_build/README.md: CPU plan work item 2 (safe defence pairs): switch use_safe_defence_pairs, candidate aggressive_s5_rxds; result on one fresh seed set, verdict FAIL (Skai completed coverage), regressions, rollback. -->
# Safe defence pairs: candidate `aggressive_s5_rxds` (work item 2)

Verdict: **FAIL** on the predeclared rule ([PREDECLARED.md](PREDECLARED.md), committed before any evaluation game). The candidate stays experimental and hidden. Nothing was tuned after the first evaluation game.

## Setup

| Item | Value |
|---|---|
| Code under test | commit `a7a7161` (tip of `review/cpu-pr2-safe-build` at the time of the run; `3cc2e8a` plus the observation-only note suffixes). Base `49bbd9f` (`origin/main`). |
| SDK | .NET SDK 8.0.134, Release build, 0 warnings |
| Data digest | `c659d87052519dd5` (`content_digest` of every record, identical in all arms) |
| Map | `prototype_1v1` |
| Profiles | control `aggressive_s5`, Standard `aggressive_s5_rxdd`, candidate `aggressive_s5_rxds` (= Standard plus `use_safe_defence_pairs`; differs only in id, header and that key; test SP-12) |
| Base seed | 4829371650284; derived game seeds listed in PREDECLARED.md and in `paired_rows.csv` |
| Commands | exactly those of PREDECLARED.md, `--jobs 2`, harness copy outside the checkout; raw output in the scratch folder `.../scratchpad/safe_build/O` (not committed) |
| Re-runs | The container restarted once during the first attempt (killed it, partial outputs discarded, everything re-run from the start with the same commands and seeds; no result had been looked at). The disk was full while part of the second run was written; the six gate files (8 complete valid records each, no error lines) and all finished traces (1 header, 2 wave records, 33 army samples, all lines valid JSON) were checked, none was short, nothing was re-run. 0 of 48 traced RESPONSE lines differ from the seeded runs. |

The P-013 Water builder was told the base seed; its own seed was not readable.

## What was built

`use_safe_defence_pairs` (optional, off by default; needs `use_raided_depot_defence` and `use_raid_exposure`; rejected with `use_builder_safety`). Only for the exempt rule SD order: up to 4 defence sites (the preferred tile first, then others of `DefenceSites` within the defence's weapon range of the depot and nearer the raid position than the depot is), up to 3 free workers per site (PickBuilder order). The first pair with `Exposed(site) == 0` and `PathExposed(worker, site) == 0` in the order site rank, distance, ID is ordered through the unchanged `TryBuild` (forced builder). None safe: `no_safe_pair`, no order, retry timer untouched, nothing reserved; the loop goes on to the next drop-off. No persistent memory was added: recomputing each think was enough. Files: `AiBrainSafeBuild.cs`, `AiBrain.cs`, `AiProfile.cs`, `aggressive_s5_rxds.json`, tests SP-1 to SP-14.

## Decision rule

| Rule | Skai | Water |
|---|---|---|
| (a) both legacy checks, at least 6 of 8 (control / Standard / candidate) | 0 / 7 / 7: pass | 2 / 8 / 7: pass |
| (b) median income after wave 1 and wave 2, candidate over control (median of the 8 per-game ratios in brackets) | 945/975 = 0.969 (1.028); 652.5/447.5 = 1.458 (1.458): pass | 1112.5/1180 = 0.943 (0.954); 877.5/840 = 1.045 (1.027): pass |
| (c) completed coverage, candidate vs Standard (control) | **6 vs 8** (1): **fail** | 8 vs 8 (2): pass |
| (d) builder deaths, candidate vs Standard (control) | 2 vs 4 (1): pass | 1 vs 8 (0): pass |
| Faction | FAIL | PASS |

**Verdict: FAIL** (PASS needed both factions). Per-game rows: `paired_rows.csv` (analysis: `gate.py`).

## Losses, idle time, coverage (8 paired games per cell)

| | Skai ctl / std / cand | Water ctl / std / cand |
|---|---|---|
| Worker deaths, all games | 115 / 24 / 24 | 71 / 30 / 19 |
| Builders killed | 1 / 4 / 2 | 0 / 8 / 1 |
| Median idle worker-seconds | 5.0 / 77.8 / 97.7 | 6.4 / 71.1 / 56.3 |
| Completed coverage passes | 1 / 8 / 6 | 2 / 8 / 8 |
| Distinct final hashes of 8 | 8 / 8 / 8 | 8 / 8 / 8 |
| Distinct metric tuples of 8 (worst loss, defence, idle, income) | 7 / 7 / 8 | 8 / 8 / 8 |

Skai details: coverage is lost in games 0 and 2 (candidate: defence nearby but no completed engaging defence; Standard passes both). Game 5 is the worst case: candidate loses 7 workers with no defence near the raided depot (Standard 1). Standard games 0 and 2 have identical metric timelines (idle 79.5, income 1455/1025) though their hashes differ. Candidate against Standard, worst-wave losses: better in 5 Skai games and 4 Water games, worse in 1 and 2. Water game 7 has the candidate's only Water builder death and the highest idle (206 s).

## How the new code acted (single traces, thinks counted per drop-off)

| Note | Skai | Water |
|---|---|---|
| `no_safe_pair` | 858 | 760 |
| `ordered_cap_exempt` (preferred site, nearest builder) | 13 | 12 |
| `ordered_cap_exempt_alt_site` | 3 | 0 |
| `ordered_cap_exempt_alt_builder` | 0 | 0 |
| Standard's `ordered_cap_exempt` for comparison | 20 | 25 |

So an alternate site was used 3 times in 16 orders, and a second builder never. The candidate's effect is almost entirely that it waits: it placed fewer orders than Standard (16 against 20 on Skai, 12 against 25 on Water), which is where the builder deaths go, and where Skai coverage and idle time are lost. A likely reason, not checked: the candidate sites lie within a few tiles of each other, so one raider reach covers them all. Nothing was tuned.

## Diagnostics (never gating)

| Cell (8 seeds, passes of both checks / completed coverage) | control | Standard | candidate |
|---|---|---|---|
| Earth raid | 0 / 0 | 8 / 8 | 5 / 8 |
| Fire raid | 0 / 0 | 6 / 8 | 5 / 8 |

Counted 10-scenario suite, script seed 1234: Standard 7/10, candidate 5/10. **Both raid scenarios flip from pass to fail** (Skai: no defence near the raided base; Water: more than 3 workers lost); nothing flips the other way. Ladder, candidate against Standard, `prototype_1v1`, 24 games with swapped starts: 10 wins of 24 (0.417; Skai mirror 6 of 12, Water mirror 4 of 12), `NO_MEASURABLE_EFFECT` (advantage -8.3, interval [-27.9, +13.4]), 24 distinct games, 0 determinism mismatches.

## Tests

SP-1 to SP-14 (blocked nearest builder, exposed preferred tile, all sites unsafe, scouts leave, two raided depots, funds, no duplicate order, the three demand-ends cases, key validation, key-off identical, candidate file diff, 4000-tick game). Run: the SP tests (13 passed); `AiRaidDefenceTests` with the Dd7, Bs7 and Sp14 pin tests (81 passed, 0 failed) before the last commit; after it the filter `SkirmishAiTests`, `AiDifficultyTests`, `AiRaidDefenceTests`, `RaidTraceTests` and `Sp14` on the tip: 108 passed, 0 failed, 0 skipped (the SkirmishAiTests pin `7db0f85b44f92fd8` is among them). Pins unchanged: `aggressive_s5` 4000-tick hash `5865c21561f4eb86` (Sp14 and Dd7 assert it). Not run: the full suite (about 1 h 40 min), the rest of `Rts.Sim.Tests.Ai`.

## Trace follow-up (coordinator, 15 Dec 2026)

Read from the single traces of Skai games 0, 2 and 5 (defence notes, defence list and worker deaths in tick order; same seeds, no new games):

- **Games 0 and 2.** Standard orders the Perch Tower at the raided expansion depot 2.5 s after the raiders are seen (tick 2510) and it completes at tick 2871; the depot lives. The candidate reports `no_safe_pair` at that depot from tick 2500 on every think until the depot is destroyed, then builds its first tower at the main base (tick 3220, alternate site). The raiders do not pass through; they stay at the depot until something drives them off, so no safe pair appears while the depot still stands.
- **Game 5.** Same start (no order at the first raided depot, which Standard also loses, after its tower completes). In the second wave the candidate loses 7 workers between ticks 5023 and 5182 within about 2 tiles of its completed tower at (33.5, 24.5). Why that tower did not protect them was not checked (the trace does not record tower shots here).
- **What this means for a third candidate.** Waiting is the whole cost. A variant that takes a safe pair when one exists and otherwise orders exactly as Standard does would differ from Standard only when a safe pair exists at the moment Standard orders, and the traces show that is rare (858 and 760 `no_safe_pair` thinks against 3 alternate sites and 0 alternate builders). No third candidate of this kind is planned. Builder deaths are 4 of 24 (Skai) and 8 of 30 (Water) worker deaths under Standard; the larger share in the raid observation report is workers killed after an evacuation order or beside a standing tower, which is where the next change should look.

## Rollback

Leave the key off (it is off in every profile except `aggressive_s5_rxds`, which is hidden). To remove the code revert commits `3cc2e8a` and `a7a7161` (and delete this folder); Standard `aggressive_s5_rxdd` is untouched.
