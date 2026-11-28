<!-- rts/docs/reports/water_ai_diagnosis/README.md -->
<!-- Diagnosis report (28 Nov 2026) of two faults in the Water skirmish AI on prototype_1v1: (A) no Leviathans, (B) the 300 s army collapse when Water gets more mobile anti-air (variant V1 of proposals/water_dry_ground_anti_air.md). Traced on spent seeds only, with scratch instrumentation that was never committed to code. Names each root cause to file and function, gives the evidence tables and what could not be established. The fixes are specified in rts/docs/specs/ai_water_fixes.md. Part of rts/docs/reports. -->
# Water AI diagnosis: no Leviathans, and the 300 s collapse with more anti-air

Written 28 Nov 2026 against `main` at `872bd1d`. Release build. No product code or committed data was changed.

## Summary

- **A. Leviathans.** The Leviathan **is** chosen: it has a weight above 0 in every think of every opening, and Leviathan Plans are researched in 69 of 72 games. But it is unlocked late, a median of **363 s**, after the median Water overrun at **325 s**. After that it is almost never paid for. The production rule re-picks its most-needed unit every think and holds money for that unit for one think only. The Leviathan's mix weight is about 30 of 1,000 except in brief spikes, and the common bank is near 0. So a 300-common unit is never saved for. Result: 18 of 72 games train one, at a median of 483 s, and **none before the overrun**.
- **B. Collapse with V1.** The designer's inference is **mostly wrong**. The difference is **when Water attacks**, not where it spends.
  - On base data, the attack test (`AiBrainFight.PredictedAttack`) is held back by an accident. The enemy model contains token flyers that no scout has seen: one Roc Rider implied by a seen Roost, one Thunderhead implied by a seen Windspire. Graspers and Reef Runners cannot hit flyers, so the predicted advantage stays near 0 until Spoutlings join, around 220 to 300 s.
  - V1 lets Reef Runners hit those token flyers, which removes the brake. Water then attacks earlier in 34 of 36 games (median 210 against 240 s; 18 games before 210 s against 0), with less army (16.5 against 21 supply). It loses 34 army supply between 150 and 300 s against 18.5, while Skai's losses do not change (6 against 7).
  - The turret change is a side effect of the same token Roc Rider. The total army spend did not fall.

## Sources and method

- Read: `CLAUDE.md`, `STATUS.md`, `proposals/water_dry_ground_anti_air.md` (2.1, Q-3), `reports/roster_numbers_2/`, `reports/ai_midgame/` (README, the four committed traces, the `self_s5/balance.jsonl` records, never tabulated before), `specs/ai_midgame_window.md`. Code: `rts/src/Ai/AiBrain.cs` (`Produce`, `ResearchForMix`, `TechPrerequisite`, `StaticDefence`, `OwnAnswers`, `PoolAnswers`), `AiBrainFight.cs` (`PredictedAttack`), `AiCounter.cs` (`PredictorMix`, `Integers`), `AiIntel.cs` (`ModelCounts`, `SeenCounts`), `AiBrainBudget.cs`, `AiProfile.cs`; profile `rts/data/ai/aggressive_s5.json`.
- **Seeds:** only spent seeds: 20261209 (`ai_midgame`), 20261203 (`roster_numbers_2`), 20261127 (the proposal's trials). Neither 20261213 nor 20261128 was used.
- **Instrumentation:** a scratch copy of `rts/src/Ai` with one stderr line per Water think: bank, reservations, mix weights, own army, producer queues, finished research, unmet requirements, stance. It also logs every production, research, build and attack decision, including the predicted advantage, the enemy entries the predictor saw and the sighted enemy supply. It is in `diag.patch`, gated by `RTS_DIAG`, and is for reproduction only. Logging changed no game: the traced game 1 of 20261209 reproduces the committed `state_hash` `43d57a5948bd7c99`.
- **V1** (as in the proposal): scratch data copy with `units/water/reef_runner.json` `can_target` `["ground", "water", "air"]` and `can_target_air_on_water` removed. Deleted after use.
- **Runs:**
  - The proposal's trial, reproduced exactly: `--balance --profile aggressive_s5 --maps prototype_1v1 --matchups skai_vs_water --games 36 --seed 20261127 --jobs 4` on base and on V1 data.
  - 72 instrumented traces of the same games: `--trace ... --seed 20261127 --game 0..35 --profile-a aggressive_s5 --profile-b aggressive_s5 --max-game-seconds 360`.
  - 3 full instrumented traces on 20261209 (games 1, 16, 64), the designer's water_leviathan_tech games.
  - Small scratch trials of candidate rules (B.4, A.4).

## A. Why Water trains no Leviathans

### A.1 Population (committed records, never tabulated before)

`reports/ai_midgame/self_s5/balance.jsonl` (seed 20261209, 72 Water slot-games, `aggressive_s5` both sides). Times are completion times from `first_tick`. "Overrun" is the record's `overrun_second`.

| Opening (games) | Leviathan Plans done | Plans done, median s | Brinecaster Plans done first | Games with at least 1 Leviathan | First Leviathan, median s | Overrun, median s | Leviathan alive before overrun |
| --- | --- | --- | --- | --- | --- | --- | --- |
| standard (22) | 22 | 402 | 20 | 4 | 439 | 318 | 0 |
| grasper_pressure (13) | 11 | 333 | 7 | 5 | 503 | 325 | 0 |
| fast_expand (18) | 17 | 381 | 17 | 4 | 494 | 330 | 0 |
| leviathan_tech (19) | 19 | 329 | 11 | 5 | 462 | 347 | 0 |
| **all (72)** | **69** | **363** (quartiles 329 / 409) | **55** | **18** (19 units) | **483** (459 / 503) | **325** (296 / 373) | **0** |

Same table on `roster_numbers_2` (seed 20261203): `main_before` 33 games with a Leviathan, 41 units, 4 before the overrun; `main_after` 20 games, 23 units, 1 before the overrun. Water's first rare income comes in the 150 to 180 s bucket in every game. Rare gathered by 300 s: median 432 (quartiles 355 / 530).

So "0 per game" is the median, not the rule: about one game in four trains one Leviathan, almost always after the game is lost.

### A.2 Tick by tick: game 1 of 20261209 (Water `water_leviathan_tech`, overrun 317 s, Water HQ dies at 513 s)

| Tick (s) | What happens (instrumented think lines) |
| --- | --- |
| 790 (40) | Build-order step "Reef Workshop at supply 12" is due. Rule R reserves 150 common and 50 rare. Water has no rare. |
| 3340 (167) | First rare in the bank. |
| 4080 (204) | Reef Workshop placed. It completes at 4680 (234). |
| 4680 (234) | Rule RQ-1 asks for Leviathan Plans for one think. From 4690 it asks for Brinecaster Plans (mix weight `ink_lobber` 55 above `leviathan` 41: the opening's composition has Brinecaster 20, Leviathan 10). |
| 5590 (280) | Brinecaster Plans bought (125 rare). Done 6189 (309). |
| 6740 (337) | Leviathan Plans bought (175 rare). Done 7639 (382). |
| 7800 (390) | First think with the Leviathan as head of production: rule R holds 300 common with 75 in the bank. Bought at 8030 (401). |
| 9229 (461) | First Leviathan complete. Water's army was already 0 at 8400 (420). |

### A.3 After unlock: chosen, but never paid for (three full traces, every think)

| Game (seed 20261209) | Unlocked (s) | Thinks after unlock | Shell Forge idle | Leviathan head of production (thinks) | Longest run as head (thinks) | Leviathan mix weight min / median / max | Common bank, median | Leviathans bought |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 382 | 263 | 132 | 34 | 27 | 0 / 484 / 741 | 30 | 1 (401 s) |
| 16 | 312 | 380 | 224 | 93 | 77 (after income ended) | 31 / 31 / 731 | 55 | 0 |
| 64 | 313 | 387 | 183 | 62 | 48 (after income ended) | 29 / 29 / 729 | 160 | 0 (ordered at 502 s, not finished) |

Reading game 16 (code and trace):
- The single Shell Forge is idle in 224 of 380 thinks, so the producer is not the limit.
- The Leviathan's weight is the base share alone, about 31 (`AiCounter.Integers`: (1 - k) x 1,000 x 10 / 96 with k = 0.7). It jumps to 500 to 730 only in the thinks when the predictor puts it within `counter_keep_fraction` (0.9) of the best unit (`AiCounter.PredictorMix`).
- In those thinks it becomes the head (`AiBrain.Produce`, `PickByDeficit`), and rule R holds 300 common. One or two thinks later the mix flips back. The hold is released, and nine Tidepools spend the bank on 75 to 100 common units.
- The bank reached 300 in 42 thinks, never while the Leviathan was the head.

### A.4 Best case under the current data (arithmetic, inference)

Rare comes from the field at (30, 13) once the natural depot stands. The first rare arrives at 150 to 180 s, and 432 rare are gathered by 300 s (median). The chain to the first Leviathan costs:
- Reef Workshop: 50 rare, 30 s to build;
- Brinecaster Plans: 125 rare, 30 s, at the same researcher (only when it goes first);
- Leviathan Plans: 175 rare, 45 s;
- Leviathan: 300 common and 80 rare, 60 s at the Shell Forge.

That is 430 rare with Brinecaster Plans first, or 305 without. With a perfect order and no waiting for common:
- Workshop at about 190 s, done at 220;
- Leviathan Plans paid at about 255, done at 300;
- first Leviathan out at about **360 s**.

That is still after the median overrun (325 s). No AI rule puts a Leviathan into the 180 to 300 s fight on this data. That would take a cheaper or faster tech chain or an earlier rare income, which are design questions (spec Q-1).

### A.5 Root cause of A, named

1. **Starved after unlock (the AI fault).** Three code paths together leave the 300-common Leviathan unpaid:
   - `AiBrain.Produce` picks the head by deficit every think, and its rule-R reservation lasts one think.
   - `AiCounter.PredictorMix` / `Integers` gives the Leviathan the base share (about 30 of 1,000) except in brief spikes.
   - The bank is held near 0 by up to ten producers.
2. **Late unlock (partly the AI, mostly the data).**
   - `AiBrain.ResearchForMix` (rule RQ-1) ranks research by mix weight and stops at the first item it waits for. So Brinecaster Plans go first in 55 of 72 games, and in 11 of 19 games of the Leviathan opening itself, whose composition weighs the Brinecaster twice the Leviathan.
   - The rare-gated chain cannot finish before about 300 s (A.4).
3. **The game ends first.** The overrun comes a median 38 s before Leviathan Plans complete.

Answer to the question asked: "chosen but never affordable" after unlock (starved by other spending, through the one-think reservation and the thrashing weight). Before unlock it is tech-gated by rare, and the game is decided before either matters.

## B. Why more mobile anti-air makes Water's 300 s army worse

### B.1 The proposal's trial, reproduced exactly

Paired by game index, 36 games, seed 20261127; exact two-sided sign test on decisive pairs; V1 relative to base, from Water's view. Every row matches the proposal's table.

| Measure | Base median | V1 median | V1 higher / lower | p |
| --- | --- | --- | --- | --- |
| Water won | 0 | 0 | 0 / 0 | 1 |
| Water army supply at 180 s | 11 | 13 | 33 / 0 | below 0.0001 |
| Water army supply at 300 s | 26 | 17.5 | 6 / 28 | 0.0002 |
| Army ratio Water / Skai at 300 s | 0.78 | 0.54 | 7 / 29 | 0.0003 |
| Skai army supply at 300 s | 33 | 34 | 21 / 7 | 0.013 |
| Coral Turret spend, whole game | 300 | 200 | 4 / 20 | 0.0015 |
| **Army spend, whole game (common)** | 8,013 | 8,575 | 19 / 17 | 0.87 |
| **Spend to 300 s, all categories (common)** | 4,575 | 4,725 | 27 / 5 | 0.0001 |
| Income to 300 s (common) | 5,983 | 6,065 | 24 / 11 | 0.041 |
| Trained: Reef Runner / Spoutling / Pummeler (`grasper`) / Shellback | 24 / 10.5 / 25.5 / 12 | 22 / 8.5 / 34 / 13 | 8/24, 8/27, 27/8, 18/14 | 0.007, 0.002, 0.002, 0.60 |
| Overrun second | 342.5 | 336 | 20 / 16 | 0.62 |

V1 Water spends **more** before 300 s and earns more. Its army spend did not fall, and it trains more Pummelers. No spending reallocation explains a 300 s army that is a third smaller.

### B.2 When it attacks and what it loses (72 instrumented traces, `traces_v1.txt`)

"First attack decision" is the first think in which `PredictedAttack` returns attack (`win`). The advantage, the army supply and the sighted enemy supply are those of that think.

| Measure | Base | V1 |
| --- | --- | --- |
| First attack decision, median s | 240 | **210** (earlier in 34 of 36 games, later in 1) |
| First attack decision before 210 s | 0 games | **18** games (7 at 146 to 147 s, grasper_pressure) |
| Water army supply at that decision, median | 21 | 16.5 |
| Sighted enemy army supply at that decision, median | 12 | 5.1 |
| Base's predicted advantage at the tick of V1's first decision | median about 0.05, below `attack_min_advantage` 1.3 with a flyer in the enemy model in **35 of 36** | |
| Water army supply lost 150 to 300 s, median | 18.5 | **34** (more in 33 of 36 games) |
| Skai army supply lost 150 to 300 s, median | 7 | 6 |
| First Coral Turret order, median s | 123 (before 150 s in 36 of 36) | 191 (before 150 s in 0) |
| Coral Turrets ordered by 300 s, all games | 72 | 69 |

Example, game 0 (`water_grasper_pressure`): base attacks at 228 s with 23 supply (advantage 11.4). V1 attacks at 146 s with 8 supply (advantage 3.0), loses 4 Pummelers and 2 Reef Runners by 210 s, and holds 18 supply at 300 s against base's 32. At 135 s the predictor's enemy side in both runs was `roc_rider 0.5, stormcaller 0.5, talon_archer 0.5, thunderhead 0.5, windrunner 0.5`. That is the implied count 1 of every type a seen Roost or Windspire trains, times `undefended_army_share` 0.5; no Skai army unit had been seen. Against that side base Water's predicted advantage was 0.02 and V1's was 1.1 to 1.7, rising past 1.3 at 8 supply.

### B.3 Root cause of B, named

- **Decision rule:** `AiBrainFight.PredictedAttack` (D.1) decides on the enemy model from `AiIntel.ModelCounts`. The model's unseen part is a token: `enemy_model_implied_count` (1) of every army type a known enemy structure trains. It ignores the type's requirements (the Thunderhead needs a Storm Spire and research) and the clock. No minimum share of the enemy army has to have been seen.
- **What base relies on:** a token Roc Rider and Thunderhead that Pummelers and Reef Runners cannot hit, so the predicted advantage stays near 0 until Spoutlings arrive (rare from 150 s, 25 rare each). This accidental brake is why base Water masses to about 21 supply and attacks at about 240 s.
- **What V1 changes:** Reef Runners can hit the token flyers, so the brake is gone. Water attacks as soon as `attack_min_supply` is met, at about 210 s, with about 16 supply and having seen about 5 supply of Skai's army. It loses the 150 to 300 s trade (34 against 6 supply) into Skai's real army.
- **The turret change** (rule SD step 3, `AiBrain.StaticDefence` with `OwnAnswers` / `PoolAnswers`): base orders a Coral Turret at about 123 s in every game against the same token Roc Rider, because no own or affordable pool unit hits air before rare (the Spoutling costs 25 rare). V1's Reef Runner answers the layer, so the first turret waits until 191 s. That 100 common becomes one more Pummeler, which is the +2 supply at 180 s. The total number of turrets by 300 s is unchanged (72 against 69).
- **The designer's inference, judged:** "the AI moved spending out of turrets, Spoutlings and Reef Runners into an early army that lost the 180 to 300 s fight".
  - The early army and the lost fight are right.
  - The mechanism is wrong. It is attack timing (the attack rule losing an accidental brake), not a spending reallocation. Army spend is unchanged, spend before 300 s is higher, and the turret shift is 100 common.
  - The lower Reef Runner and Spoutling counts come after the losses. Their exact cause is not established (B.6).

### B.4 Trial of the proposed gate (spent seed 20261127, one value, set before the run)

A scratch gate in `PredictedAttack`, switched on for both AIs: no attack decision while the sighted enemy army supply (`AiIntel.SeenCounts`, the same sighted part that the predictor mix takes its confidence from) is below 8. 8 is the existing `counter_full_confidence_supply` of `aggressive_s5`, chosen before the run; no other value was tried. Same 72 traces (`traces_v1_seen_gate.txt`). Army ratio at 300 s and medians:

| Arm | First attack decision, median s | Water army lost 150 to 300 s | Water army at 300 s | Ratio at 300 s |
| --- | --- | --- | --- | --- |
| base | 240 | 18.5 | 26 | 0.78 |
| V1 | 210 | 34 | 17.5 | 0.54 |
| base + gate | 264 | 15.5 | 29.5 | 0.82 (base to base + gate 14 / 7, p 0.19) |
| V1 + gate | 231 | 25.5 | 23 | 0.70 (V1 to V1 + gate 21 / 7, p 0.013) |

With the gate, V1 against base is 12 / 24 (p 0.065) instead of 7 / 29 (p 0.0003). The gate removes about half the collapse: the remaining gap is the token-flyer brake, which still holds back base but not V1. Two other trials did **not** work and are not proposed:
- A parity floor (the enemy side assumed at least as large as the own army, scaled before or after `undefended_army_share`): the predictor still gives Water 1.35 to 3.0 at 8 supply.
- The midgame candidate `aggressive_s5_mid` (rule FK, kite factor 0.4): V1 Water still attacks at 146 s with 8 supply (advantage 2.2).

Both say the predictor over-rates Water's small ground army against Skai's at this stage. A gate on sighted information works around that; it does not fix the predictor.

### B.5 Trial of the commitment rule for A (three games, information only)

Scratch rule: once the head of production waits for money, it stays the head for up to 20 s (value set before the run). Every game diverges early, because the rule acts on every unit.
- Game 16: 1 Leviathan, ordered at 352 s; 0 before.
- Game 64: one ordered at 443 s, not finished before the HQ died; 0 before.
- Game 1: 0; 1 before.

Too few games to say more than "it can make the Leviathan get bought".

### B.6 What I could not establish

- Why V1 trains fewer Reef Runners and Spoutlings and more Pummelers. The predictor-mix weights shift, but I did not separate the mix's response to Reef Runner anti-air from the response to the losses.
- Whether the predictor's over-rating at 8 to 16 supply is kiting, staging and trickle, or Skai's real army being 1.5 to 2 times the sighted part. The kite rule did not remove it (B.4), and the fight-level sweep says Water's mix wins at equal value (+0.69), so the error is in the game situation and not in the unit numbers.
- Whether the gate helps Water win. No arm of any trial won a game for Water. The win effect expected in the spec is "none measurable".
- Whether the token flyers matter in other matchups (Skai against Skai, Water mirror). Not traced.
- Rare economy: why the first rare arrives at 150 to 180 s when the natural depot stands at about 100 s. Not traced; it bounds A (A.4).

## Files

- `README.md`: this report.
- `traces_v1.txt`, `traces_v1_seen_gate.txt`: per-game tables of the 72 diagnostic traces, without and with the trial gate.
- `diag.patch`: the scratch instrumentation and trial switches (not to be applied).
- Not committed (scratch, about 30 MB): the per-think logs, the trace outputs and the two 36-game balance outputs.
