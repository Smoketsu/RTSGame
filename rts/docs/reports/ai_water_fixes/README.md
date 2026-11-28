<!-- rts/docs/reports/ai_water_fixes/README.md -->
<!-- Report of measurement WF-B (rts/docs/specs/ai_water_fixes.md section 4) of the candidate aggressive_s5_w (rules HC, RF, SG) on base seed 20261213: every bar, guard and verdict, the commands and wall times, deviations and what was not checked. Verdict: Drop. Part of rts/docs/reports/ai_water_fixes. -->
# WF-B report: aggressive_s5_w (rules HC, RF, SG), seed 20261213

Written 28 Nov 2026 by the WF-B builder. Measured commit `75d51ba` (branch `review/ai-water-fixes-build`, WF-1 on top of `origin/main` `872bd1d`; later commits on the branch only add run outputs and this report). Release build, `--no-build`, `--jobs 4`. Nothing (value, bar, weight, key, seed) was changed after a result.

## Verdict: **Drop**

Under spec 4.4 any bar WORSE, a failed guard, or neither WB-2 nor SV-1 BETTER gives Drop. All three hold:

- **WB-3 is WORSE** (army ratio Water over Skai at 300 s, head to head, 24 better / 47 worse, p 0.0086).
- **The response guard FAILS** (`RESPONSE_GUARD FAILS RG-b`: B 11, C 2, p 112 in ten-thousandths, i.e. 0.0112).
- **Neither mechanism bar is BETTER**: WB-2 17 / 21 (p 0.63), SV-1 43 / 29 (p 0.125).
- WB-1 shows no effect (0 of 72 pairs differ), as stated in 4.5.

WF-1 is not to be merged. The branch and this report stay for the record. There is no revision round on 20261213.

## Commands, wall times, data commit

Exactly the spec's 4.1 commands (driven by a script kept out of the repository), in that order, `RTS_CHUNK_GAMES=1`, `RTS_WORKER_CACHE=<folder>`. Wall time is the run's own elapsed time.

| Run | Games | Wall time |
| --- | --- | --- |
| h2h (paired water) | 144 | 2,380 s |
| h2h_skai (paired skai) | 144, re-tally of `cache_h2h` | 171 s (the cache held 144 files before and after, so it replayed no game) |
| self_s5 / self_w | 72 each | 1,167 s / 1,228 s |
| v1_s5 / v1_w (V1 scratch data) | 72 each | 1,264 s / 1,246 s |
| mirror_skai / mirror_water | 48 each | 340 s / 1,365 s |
| respseeds s5 / s5_w | 8 seeds, seed 20261128 | 535 s / 578 s |
| traces | 8 games to 600 s | not timed |

- Stop checks: the `h2h` header reads `pairing kind: skai:full,water:full`; `h2h_skai` replayed no game. Both passed.
- The four behaviour runs and the response runs exit with code 2 (a harness check failed): `hq_move_new_income` FAILs for **both** profiles (48 and 60 violations of 144 for s5_w and s5), as in `reports/ai_midgame`; the summary line reads `passed=12 of=13` in all four. Not a candidate effect.
- **V1 data diff** (scratch copy of `rts/data` outside the repository, deleted after the run; `v1.diff`): `units/water/reef_runner.json` `can_target` `["ground", "water", "air"]`; `can_target_air_on_water` and its comment line removed.
- Data commit: `rts/data` at `75d51ba` plus the V1 copy above. `suite_chunks.md` has the full suite.

## Bars

Computed from `h2h/behaviour.jsonl` and the `--balance` files by a throwaway script (not committed). It reproduces the harness `BEHAVIOUR_PAIRED` lines for `won`, army ratio and worker losses exactly (0 / 0 / 72, 24 / 47 / 1, 28 / 35 / 9). Exact two-sided sign test, 0.05, ties left out; counts are from the candidate's view. A pair with a null or zero Skai army at 300 s would be left out of the army ratio; none was (the counts add up to 72 in every run). Per-pair rows: `pairs.md`.

| ID | Measure | Base median | Candidate median | better / worse / ties | p | Result |
| --- | --- | --- | --- | --- | --- | --- |
| **WB-1** primary | Water won (higher) | 0 | 0 | 0 / 0 / 72 | 1.0000 | not significant, not WORSE |
| **WB-2** mechanism HC, RF | Water Leviathans trained (higher) | 0 | 0 | 17 / 21 / 34 | 0.6271 | **not BETTER** |
| **WB-3** | Army ratio Water / Skai at 300 s (higher) | 0.879 | 0.750 | 24 / 47 / 1 | 0.0086 | **WORSE** |
| **WB-4** | Water income to 300 s, common (higher) | 5,962.5 | 5,970 | 30 / 40 / 2 | 0.2820 | not WORSE |
| **WB-5** | worker_losses_pre_overrun (lower) | 4 | 5 | 28 / 35 / 9 | 0.4500 | not WORSE |

Secondary (SV-1 is judged; the rest reported):

| ID | Run | Measure | Base median | Candidate median | better / worse / ties | p | Result |
| --- | --- | --- | --- | --- | --- | --- | --- |
| SB-1 | self | Water won | 0 | 0 | 0 / 0 / 72 | 1.0000 | not significant |
| SB-2 | self | Leviathans trained | 0 | 0 | 13 / 14 / 45 | 1.0000 | not significant |
| SB-3 | self | Army ratio at 300 s | 0.828 | 0.792 | 30 / 41 / 1 | 0.2351 | not significant |
| SB-4 | self | Income to 300 s | 5,955 | 5,992.5 | 34 / 35 / 3 | 1.0000 | not significant |
| SB-5 | self | Worker losses pre overrun (lower) | 5 | 5 | 27 / 31 / 14 | 0.6940 | not significant |
| **SV-1** | v1 | Army ratio at 300 s (higher) | 0.477 | 0.638 | 43 / 29 / 0 | 0.1249 | **not BETTER** |
| SV-2 | v1 | Water won | 0 | 0 | 0 / 0 / 72 | 1.0000 | not significant |
| (reported) | v1 | Leviathans trained | 0 | 0 | 12 / 4 / 56 | 0.0768 | not significant |
| (reported) | v1 | Income to 300 s | 6,125 | 6,030 | 31 / 41 / 0 | 0.2888 | not significant |
| (reported) | v1 | Worker losses pre overrun (lower) | 5.5 | 4.5 | 38 / 19 / 15 | 0.0163 | BETTER |

Two things the reader should see:

- The harness's own `income_by` check (a different measure from the spec's WB-4, which sums the first ten 30 s buckets) reads 25 better / 47 worse, p 0.0128, WORSE, in `h2h/behaviour.md`. The spec's WB-4 as written is not significant, so it is reported as not WORSE here, but income is the risk the spec named in 4.5 (rule HC).
- SV-1 leans the right way (43 / 29; the trial gave 21 / 7 for the gate alone) but does not reach significance with 72 pairs. The spec's power estimate assumed a true better share of 0.7.

## Guards

| ID | Check | Evidence | Holds |
| --- | --- | --- | --- |
| WG-1 | h2h_skai, Skai `won` | 0 / 0 / 72 (Skai wins every game in both arms) | yes |
| WG-2 | mirror_skai `won` (24 pairs) | 3 / 4 / 17, p 1.0000 | yes |
| WG-3 | mirror_water `won` (24 pairs) | 4 / 6 / 14, p 0.7539 | yes |
| **RG** | seeded response guard | `RESPONSE_GUARD FAILS RG-b` (below) | **NO** |
| WG-4 | clean commands | (a) all eight candidate traces, both sides: `commands rejected, whole game=-` and no timeline line with a rejection (the `aggressive_s5` traces too); (b) spot check 0 mismatches in all six behaviour runs | yes |
| WG-5 | variety | (a) pairing kind `full` in every run; openings identical in `self_s5` and `self_w` game by game (72 of 72); (b) `harass_squads` Water in h2h 20 / 28 / 24 (p 0.3123), Skai in h2h_skai 19 / 21 / 32 (p 0.8746): not WORSE; (c) no army unit type with baseline median at least 2 has candidate median 0 in any opening of either faction; (d) each side alive at 300 s in each candidate trace starts an Attack stance (table below) | yes |
| WG-6 | suite and pins | full suite green on the final WF-1 code, in chunks (`suite_chunks.md`); no existing pin moved; three profile-list exemptions extended in existing tests (Deviations) | yes |

Response guard (`response_guard.txt`, seed 20261128, 8 seeds per scenario):

| Scenario | Baseline passed | Candidate passed | B | C |
| --- | --- | --- | --- | --- |
| roc_rush skai / water | 8 / 8 | 8 / 4 | 0 / 4 | 0 / 0 |
| mass_pummeler skai / water | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| mass_windrunner skai / water | 8 / 8 | 8 / 8 | 0 / 0 | 0 / 0 |
| worker_raid skai / water | 0 / 2 | 0 / 1 | 0 / 2 | 0 / 1 |
| turtle skai / water | 3 / 8 | 3 / 4 | 1 / 4 | 1 / 0 |

Suite: B 11, C 2, `RESPONSE_GUARD FAILS RG-b`. Water's roc_rush and turtle scenarios each lose 4 of 8 seeds, the turtle risk the spec named in 4.5 for rule SG.

First Attack stance (seconds) in the traces, P0 Skai / P1 Water, `aggressive_s5` against `aggressive_s5_w`: game 0 267 / 244 against 223 / 233; game 1 242 / 338 against 241 / 374; game 2 217 / 277 against 198 / 272; game 3 300 / 252 against 242 / 239. Stance, attacks and losses at 150 to 360 s: `traces_150_360.md`. The four candidate traces end at 551, 540, 513 and 467 s (Skai wins every one); the baseline's at 525, 446, 547 and 597 s.

## Reported, not judged (4.6; medians over the Water slot-games, throwaway script)

```
h2h base Water n=72
  trained median per type: {'water.grasper': 29.0, 'water.ink_lobber': 0.0, 'water.leviathan': 0.0, 'water.reef_runner': 24.0, 'water.shellback': 10.0, 'water.spoutling': 10.0, 'water.tender': 35.0}
  water army 180/300/450:  [12.0, 28.5, 12.5]  skai: [13.0, 33.0, 65.0]
  first Leviathan tick median (games with one): 9554.0 games with one: 24 units: 25
  games with a Leviathan trained before overrun_second: 0
  Leviathan Plans first_tick median: 7459.0 games with plans: 70
  income per 30 s bucket median: [187.5, 300.0, 395.0, 490.0, 640.0, 720.0, 762.5, 825.0, 855.0, 870.0]
  worker losses pre-overrun median: 4.0 overrun s median: 331.5 end tick median: 10511.5
h2h cand Water n=72
  trained median per type: {'water.grasper': 28.0, 'water.ink_lobber': 0.0, 'water.leviathan': 0.0, 'water.reef_runner': 24.0, 'water.shellback': 11.0, 'water.spoutling': 11.0, 'water.tender': 35.5}
  water army 180/300/450:  [12.0, 25.0, 18.5]  skai: [13.0, 33.5, 68.0]
  first Leviathan tick median (games with one): 9273.5 games with one: 20 units: 21
  games with a Leviathan trained before overrun_second: 0
  Leviathan Plans first_tick median: 7108.5 games with plans: 70
  income per 30 s bucket median: [187.5, 300.0, 395.0, 490.0, 640.0, 725.0, 765.0, 830.0, 845.0, 865.0]
  worker losses pre-overrun median: 5.0 overrun s median: 331 end tick median: 10798.0
self base n=72
  trained median per type: {'water.grasper': 27.0, 'water.ink_lobber': 0.0, 'water.leviathan': 0.0, 'water.reef_runner': 24.0, 'water.shellback': 10.0, 'water.spoutling': 11.0, 'water.tender': 35.0}
  water army 180/300/450:  [12.0, 28.0, 11.5]  skai: [13.0, 33.0, 67.0]
  first Leviathan tick median (games with one): 9653.5 games with one: 18 units: 19
  games with a Leviathan trained before overrun_second: 0
  Leviathan Plans first_tick median: 7258 games with plans: 69
  income per 30 s bucket median: [187.5, 300.0, 395.0, 490.0, 640.0, 720.0, 760.0, 820.0, 855.0, 870.0]
  worker losses pre-overrun median: 5.0 overrun s median: 325 end tick median: 10346.0
self cand n=72
  trained median per type: {'water.grasper': 27.0, 'water.ink_lobber': 0.0, 'water.leviathan': 0.0, 'water.reef_runner': 24.0, 'water.shellback': 10.0, 'water.spoutling': 11.0, 'water.tender': 35.5}
  water army 180/300/450:  [12.0, 25.5, 13.5]  skai: [13.0, 34.0, 67.0]
  first Leviathan tick median (games with one): 8088 games with one: 15 units: 17
  games with a Leviathan trained before overrun_second: 2
  Leviathan Plans first_tick median: 7008 games with plans: 69
  income per 30 s bucket median: [187.5, 300.0, 395.0, 490.0, 640.0, 725.0, 770.0, 832.5, 850.0, 860.0]
  worker losses pre-overrun median: 5.0 overrun s median: 331.0 end tick median: 10730.0
v1 base n=72
  trained median per type: {'water.grasper': 34.5, 'water.ink_lobber': 0.0, 'water.leviathan': 0.0, 'water.reef_runner': 23.0, 'water.shellback': 12.0, 'water.spoutling': 8.0, 'water.tender': 36.0}
  water army 180/300/450:  [13.0, 17.0, 14.0]  skai: [13.0, 34.0, 69.0]
  first Leviathan tick median (games with one): 9353.0 games with one: 4 units: 4
  games with a Leviathan trained before overrun_second: 0
  Leviathan Plans first_tick median: 7049 games with plans: 63
  income per 30 s bucket median: [187.5, 300.0, 395.0, 490.0, 650.0, 722.5, 785.0, 840.0, 860.0, 887.5]
  worker losses pre-overrun median: 5.5 overrun s median: 353.5 end tick median: 10562.5
v1 cand n=72
  trained median per type: {'water.grasper': 36.0, 'water.ink_lobber': 0.0, 'water.leviathan': 0.0, 'water.reef_runner': 23.5, 'water.shellback': 12.0, 'water.spoutling': 10.0, 'water.tender': 34.0}
  water army 180/300/450:  [12.5, 22.0, 14.5]  skai: [13.0, 34.0, 68.0]
  first Leviathan tick median (games with one): 8438.5 games with one: 12 units: 12
  games with a Leviathan trained before overrun_second: 1
  Leviathan Plans first_tick median: 7643.0 games with plans: 62
  income per 30 s bucket median: [187.5, 300.0, 395.0, 490.0, 650.0, 715.0, 770.0, 840.0, 845.0, 877.5]
  worker losses pre-overrun median: 4.5 overrun s median: 335 end tick median: 10645.5
```

Trained medians include zero games; first Leviathan and Plans times are ticks (20 per second); income buckets are 30 s each, in common. Reading, without judgement:

- Rule RF works as built: Leviathan Plans complete earlier (median tick 7,108 against 7,459 in h2h, 7,008 against 7,258 in self-play) and the first Leviathan comes earlier in self-play (8,088 against 9,653 ticks). Games with a Leviathan do not rise (h2h 20 against 24, self-play 15 against 18), and 0 (h2h) and 2 (self-play) Leviathans are trained before the overrun.
- With V1 data the candidate trains a Leviathan in 12 of 72 games against 4.
- Water's army at 300 s is lower in the candidate on base data (25 against 28.5 in h2h) and higher at 450 s (18.5 against 12.5). In the eight traces the candidate's first Attack stance is earlier in 7 of 8 sides and later in 1, so the delay rule SG is meant to cause does not show in those four games.

## Deviations from the spec

- The measurement ran on the build branch `review/ai-water-fixes-build` (WF-1 on `origin/main`), not on `main` with WF-1 merged, as the coordinator directed.
- Response runs (`--response`) also used `RTS_WORKER_CACHE` (the spec's two commands have none), for resumability; the games are the same.
- Tests WF4 to WF9 use Shellback (175 common) as unit A and Grasper (100 common) as unit B, with banks scaled to those costs, because no Water unit costs 300 common without rare. Documented in `AiWaterFixesTests.cs`.
- Three existing tests list the profiles allowed to have the fight, opening or variety switches on (`AiFightTests.DProfiles_SwitchesAndValidation`, `AiOpeningTests.L1_ShippedProfilesParse`, `AiVarietyTests`); `aggressive_s5_w` was added to each list. No pin moved and no assertion was loosened.
- The tool's two-hour limit stopped one oversized suite chunk (`ai_rest`) and one lane; those groups were split and rerun (logged in `suite_chunks.md`).

## Not checked

- Which of the three rules causes the loss at 300 s: no per-rule run was made (the spec measures the three together).
- A Leviathan before 360 s (A.4 of the diagnosis: not possible on this data).
- Determinism beyond the harness's own 2-game spot check in each run and test WF15.
- The 4.6 trace tables are for four games per profile only.
