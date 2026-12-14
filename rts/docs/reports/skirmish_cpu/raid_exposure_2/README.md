<!-- rts/docs/reports/skirmish_cpu/raid_exposure_2/README.md: second exposure-evacuation experiment of skirmish CPU plan step 2 (rule RX judged by the current gather order), plus the observation-only part B on why no tower stands near a raided base. -->
# Exposure-scoped evacuation, second round: "continue" instead of "stay", and why no tower is built

[Plan, step 2 and step 3](../PLAN.md) · [First round: raid_exposure](../raid_exposure/README.md) · [Evidence: raid_trace](../raid_trace/README.md) · Branch `review/raid-exposure-2`, two commits (part A, part B) · Nothing was tuned after seeing results. The bars, the margin (4 tiles) and the order budget (12) are those of the first round. Nulls are reported as nulls.

## Result in one paragraph

**Part A.** The defect named in the first round is fixed in rule RX (a worker that is walking to a safe field is no longer re-ordered because its position is inside a raider's reach). It does what it says on the trace: on the Skai trace (seed 1234) orders fall from 114 to 72, the most orders for one worker from 16 to 10, the "A to B to A" reversals from 28 to 10, and idle worker-seconds in the two waves from 67 / 270 to 27 / 36. It **still fails the plan's gate**, on fresh seeds, for the same two reasons as before: both raid checks pass together on 3 of 8 Skai games and 1 of 8 Water games (6 of 8 are needed), and idle worker-seconds stay 10 to 26 times the unchanged CPU's (median 109 against 10 on Skai, 181 against 7 on Water). Income after wave 1 on Skai is 0.896 of the control (bar 0.90, missed by 0.4 points, as before 0.893). Deaths fall (111 to 39 on Skai, 66 to 26 on Water), but on Water `rx` is not better than the control on the worst-wave check (it passes 6 of 8, the control 8 of 8; paired 4 better, 3 worse, 1 equal). Side effects: `rx` flips one response scenario from pass to fail (`worker_raid_water`) at seed 1234 and none the other way; in 24 mirror games against `aggressive_s5` it wins 16 (no measurable effect, p = 0.15) while idling about four times as long.

**Part B.** No refusal reason separates the games that pass the "defence nearby" check from those that fail it. Between the first hit and 330 s the rule that builds towers at raided drop-offs (rule SD) answers `value_cap` at the HQ on 5272 of 6514 thinks (81%), in passing and failing games alike (300 to 414 thinks in 15 of the 16 games), and because the HQ has the lowest ID and the rule stops its loop at `value_cap` (and after any build order), the depot behind it is not looked at in those thinks. Rule SD ordered a tower in only 6 of the 16 games (all Water, always at the HQ). Whether the check passes depends on which drop-off stands nearest the raid spawn point at 330 s: when that is the HQ the tower the opening build order places beside it (9.5, 13.5, in 10 of the 16 games) is within 10 tiles and the check passes (5 games); when it is a depot (27.5, 13.5 or 37.5, 20.5, 10 games) the nearest tower is 11 to 29 tiles away and it fails; one game has no tower at all.

## Part A: what changed

| File | Change |
|---|---|
| `rts/src/Ai/AiBrainExposure.cs` | `EvacuateExposed` judges "continue" (the current gather order) instead of "stay at the position". Header, summary and the `Consider` documentation updated. No other file of rule RX changed. |
| `rts/tests/Sim.Tests/Ai/AiRaidDefenceTests.cs` | RX-11 to RX-14 (below). No RX test was edited: RX-1 to RX-10 pass with the new rule unchanged. |

Nothing under `rts/src/Sim`, `rts/src/Game` or `rts/data/tuning` changed, and no profile file changed (no new key; `aggressive_s5_rx` and `aggressive_s5_rxr` keep their text). **The first round's numbers stay tied to commit `b779392`** (the old rule); the numbers below are for this branch, and the old rule's trace numbers are copied from the first round's report for the side-by-side table.

**The new rule for the "stay" candidate.** For each exposed worker (selection, order of service and budget unchanged):

1. "Continue" means keep the current gather order. Its key is the pair `(exposed(centre of the worker's current field), pathExposed(worker position, that centre))`.
2. All other candidates (open served fields below their cap, completed armed own structures and Rooted HQs, home) are compared with each other by the old key `(exposed, pathExposed, squared distance, kind, index or ID)`; the best of them replaces "continue" **only if strictly better on the pair, compared in that order**. Distance, kind and index never beat "continue".
3. The worker's own current field is not a separate candidate, so the worker is never counted against its own field's cap (this removes the "its target field looks full because the worker is counted on it" turn-around).
4. Everything else is as built in the first round: a field is closed only while a visible threat reaches its centre, workers hit since the last pass go first, the command budget, the `PathBlocked` test for idle assignment and rebalancing, and the rejected combination with `use_raid_workers`.

**Reading note.** The pair for "continue" uses the worker's position as the path start, so a worker that starts inside a threat's reach has `pathExposed >= 1` for every candidate; no candidate is then strictly better on the path, and only a candidate with a lower `exposed(destination)` can replace "continue". That is what the specification says and what was built.

**Tests (all new; the first four are the ones asked for).**

| ID | What it shows | Fails on the old rule? |
|---|---|---|
| RX-11 (a) | Three workers ordered to the open field 7 stand in a raider's reach on the way; none gets a second order at the next think, nor two thinks later, with field 7 at its cap counting them | yes (6 workers ordered) |
| RX-12 (b) | Workers on the closed field 6 are all ordered, and never back to field 6 | no (same behaviour, kept as a guard) |
| RX-13 (c) | A worker walking to the far field 1 inside a raider's reach is not turned to the nearer field 7 (same exposure pair) | yes |
| RX-14 (d) | 20 thinks (orders applied) with a raider beside the base: no worker gets more than one order | yes (one worker got 2) |

Checked against the old file: RX-11, RX-13 and RX-14 fail on it, so they measure the change. The switch off stays byte-identical: RX-8 (same 4000-tick game, same hash) and RX-10 pass, and no other profile reaches the code.

## Part A: measurements

All commands from the repository root after `dotnet build rts/RtsGame.sln -c Release -v q`. `H` is the harness DLL of the part A build (a copy kept in the scratch folder `S`, outside the repository); `S` = the session scratch folder `raid_exposure_2`.

### 1. The trace on seed 1234 (Skai raid scenario)

```bash
for p in aggressive_s5 aggressive_s5_rx aggressive_s5_rxr; do
  dotnet $H --data rts/data --response --profile $p --only response_worker_raid_skai.json --raid-trace $S/trace/t_$p.jsonl
done
```

Old rule = the first round's report (commit `b779392`); new = this branch. Worst wave from the harness check line.

| Measure | `aggressive_s5` | `rx` old | `rx` new | `rxr` old | `rxr` new |
|---|---|---|---|---|---|
| Deaths | 13 | 1 | 3 | 9 | 5 |
| Worst wave (60 s window) | 4 | 0 | 1 | 2 | 2 |
| First hit on a worker, wave 1 / wave 2 (s) | 124.65 / 289.00 | 125.35 / 301.40 | 233.55 / 253.35 | 125.35 / 240.65 | 143.60 / 256.50 |
| First death, wave 1 / wave 2 (s) | 125.60 / 289.60 | none / 319.65 | none / 253.45 | none / 259.75 | 144.50 / 256.50 |
| Idle worker-s, wave 1 / wave 2 | 10.2 / 0.15 | 67.05 / 269.6 | 27.15 / 35.65 | 107.1 / 249.9 | 66.35 / 178.55 |
| Worker-orders | 9 | 114 | **72** | 331 | **58** |
| Workers ordered | 8 | 19 | 16 | 20 | 17 |
| Most orders for one worker | 2 | 16 | **10** | 44 | **8** |
| A to B to A reversals | 0 | 28 | **10** | 217 | **5** |
| Re-orders of a worker within 5 s | 0 | 38 | 22 | 262 | 16 |
| Common income 60 s before / during / after wave 1 | 850 / 940 / 965 | 850 / 855 / 715 | 850 / 915 / 865 | 850 / 800 / 645 | 850 / 890 / 895 |
| Same, wave 2 (after = 30 s) | 965 / 890 / 450 | 715 / 810 / 400 | 865 / 925 / 475 | 645 / 585 / 470 | 895 / 730 / 560 |

Deaths by cause (same rules as the earlier reports): `rx` new 3 deaths, all "other" (a clear line when ordered, died later; all in wave 2, at 253.45, 308.0 and 308.1 s, the last two outside the 60 s window); `rxr` new 5 (1 never ordered with a defender in range, 2 crossed the raiders, 2 other). The first hit on a worker in wave 1 of `rx` comes 110 s later than the control's: the workers keep out of reach and idle instead (27 worker-seconds).

Reading: the fix removes most of the oscillation (reversals 28 to 10, one worker's orders 16 to 10) and about half the idle time, and income after wave 1 and 2 rises (715 to 865, 400 to 475). The 10 reversals that remain are mostly the return trips after a raid ends (for example worker 43: field, home, field, field, home, field, field, field, field, field over 170 s), which the trace counts as "reversals" because it only looks at destinations. One game; see the fresh seeds below for the gate.

### 2. The gate on fresh seeds

**Seeds.** Base seed `B` = **6083519274027**, `--seeds 8 --seed B`, games 0 to 7, scripts `response_worker_raid_skai` and `response_worker_raid_water`, map `prototype_1v1`. Freshness, as in the first round (`$S/seeds2.py`, the same checker with one more spent base): every integer of 4 or more digits on any line mentioning "seed" under `rts/docs`, `rts/tools`, `rts/tests` and `ai_eval.json` (27,117 numbers now, including the first round's report), plus the task's list (spent: 4417268905531 and 5290317746113 added to the earlier ones; never used: 20261128, 20261219, 20261223), each used as a base for games 0 to 71 of the four raid scripts and the four ladder cells, and as a literal seed: 7,562,762 seeds. **None of the 80 seeds derived from B** (16 raid games, 48 ladder games, 16 for the unbuilt Earth and Fire scripts) **is among them** (collisions 0, 80 distinct). A second candidate, 7340915268831, also gave 0; B was used. The 16 game seeds of the two raid scripts are distinct (8 per script) and every game's final state hash is distinct inside each arm, so each arm is 8 different simulations.

```bash
dotnet $H --data rts/data --response --profile <aggressive_s5|aggressive_s5_rx|aggressive_s5_rxr> --seeds 8 --seed 6083519274027 --jobs 1 --only response_worker_raid_<skai|water>.json --out <file>
```

The idle, income and order columns come from 48 single runs with `--raid-trace` on scratch copies of `rts/data` in which only the script's `seed` line was replaced by the derived seed (`$S/single.py`). Their RESPONSE lines match the seeded runs on all 48 games (check results and worst-wave losses; 0 mismatches). Table columns as in the first round: `d` = no defence near the raided base, `l` = more than 3 workers lost in a wave; idle = worker-seconds idle in the two wave windows added; income = common income in the 60 s after wave 1 and in the 30 s that remain after wave 2; worker-orders = orders that send workers elsewhere, counted per worker (ordinary re-gather orders included).

**Skai** (s5 = control `aggressive_s5`)

| g | Worst-wave losses s5 / rx / rxr | Defence nearby s5 / rx / rxr | Both checks s5 / rx / rxr | Idle worker-s s5 / rx / rxr | Income after wave 1, s5 / rx / rxr | Income after wave 2, s5 / rx / rxr | Worker-orders s5 / rx / rxr |
|---|---|---|---|---|---|---|---|
| 0 | 4 / 1 / 2 | no / no / no | fail(dl) / fail(d) / fail(d) | 10.35 / 158.05 / 190.75 | 965 / 865 / 895 | 450 / 440 / 325 | 8 / 82 / 63 |
| 1 | 6 / 2 / 1 | yes / yes / no | fail(l) / pass / fail(d) | 22.5 / 108.9 / 86.95 | 995 / 970 / 905 | 450 / 790 / 505 | 9 / 29 / 57 |
| 2 | 4 / 1 / 2 | no / no / no | fail(dl) / fail(d) / fail(d) | 10.35 / 62.8 / 244.9 | 965 / 865 / 895 | 450 / 475 / 560 | 9 / 72 / 58 |
| 3 | 5 / 2 / 2 | yes / yes / no | fail(l) / pass / fail(d) | 15.85 / 112.4 / 95.05 | 945 / 895 / 855 | 430 / 440 / 515 | 6 / 55 / 53 |
| 4 | 6 / 2 / 1 | yes / yes / no | fail(l) / pass / fail(d) | 3.75 / 108.9 / 81.95 | 995 / 970 / 905 | 435 / 775 / 520 | 8 / 29 / 58 |
| 5 | 4 / 1 / 2 | no / no / no | fail(dl) / fail(d) / fail(d) | 10.35 / 62.8 / 244.9 | 965 / 865 / 895 | 450 / 475 / 560 | 9 / 72 / 58 |
| 6 | 4 / 1 / 2 | no / no / no | fail(dl) / fail(d) / fail(d) | 10.35 / 62.8 / 244.9 | 965 / 865 / 895 | 450 / 475 / 560 | 9 / 72 / 58 |
| 7 | 4 / 1 / 2 | no / no / no | fail(dl) / fail(d) / fail(d) | 10.35 / 128.35 / 155.15 | 965 / 865 / 895 | 450 / 355 / 410 | 8 / 66 / 60 |

**Water**

| g | Worst-wave losses s5 / rx / rxr | Defence nearby s5 / rx / rxr | Both checks s5 / rx / rxr | Idle worker-s s5 / rx / rxr | Income after wave 1, s5 / rx / rxr | Income after wave 2, s5 / rx / rxr | Worker-orders s5 / rx / rxr |
|---|---|---|---|---|---|---|---|
| 0 | 3 / 3 / 4 | no / no / no | fail(d) / fail(d) / fail(dl) | 7.0 / 198.1 / 112.65 | 1210 / 1130 / 1080 | 830 / 715 / 745 | 7 / 41 / 40 |
| 1 | 3 / 1 / 2 | no / no / no | fail(d) / fail(d) / fail(d) | 0.5 / 101.6 / 65.6 | 1225 / 915 / 995 | 810 / 550 / 850 | 9 / 38 / 19 |
| 2 | 3 / 1 / 3 | yes / no / no | pass / fail(d) / fail(d) | 0.5 / 48.95 / 149.35 | 1150 / 1230 / 1050 | 850 / 860 / 575 | 9 / 12 / 37 |
| 3 | 1 / 4 / 4 | no / no / no | fail(d) / fail(dl) / fail(dl) | 36.0 / 194.75 / 125.35 | 1575 / 1225 / 1195 | 1105 / 530 / 920 | 10 / 53 / 46 |
| 4 | 3 / 0 / 4 | no / no / no | fail(d) / fail(d) / fail(dl) | 6.95 / 227.25 / 97.5 | 1185 / 1120 / 1130 | 850 / 560 / 605 | 7 / 46 / 37 |
| 5 | 2 / 1 / 2 | no / yes / yes | fail(d) / pass / pass | 5.8 / 43.45 / 73.25 | 1135 / 1075 / 1340 | 865 / 865 / 870 | 10 / 15 / 21 |
| 6 | 1 / 3 / 4 | yes / no / no | pass / fail(d) / fail(dl) | 21.95 / 174.15 / 117.5 | 1640 / 1225 / 1195 | 1250 / 435 / 875 | 5 / 58 / 44 |
| 7 | 3 / 4 / 2 | yes / no / no | pass / fail(dl) / fail(d) | 11.95 / 188.65 / 124.25 | 985 / 900 / 830 | 450 / 360 / 630 | 13 / 32 / 52 |

Distinct games at metric level (same worst loss, defence result, idle time and income): Skai control 4 of 8, `rx` 6, `rxr` 6; Water 8, 8, 8. State hashes differ in all 8 games of every arm (repeated rows are the same behaviour reached from a different opening draw).

**Gate** (the plan's proposal, unchanged: both raid checks pass on at least 6 of 8 seeds per faction, and median common income in the minute after each wave at least 90% of the unchanged CPU on matched seeds)

| | Skai | Water |
|---|---|---|
| Both checks pass: control / `rx` / `rxr` | 0 / 3 / 0 of 8 | 3 / 1 / 1 of 8 |
| Loss check alone: control / `rx` / `rxr` | 0 / 8 / 8 of 8 | 8 / 6 / 4 of 8 |
| Defence-nearby check alone: control / `rx` / `rxr` | 3 / 3 / 0 of 8 | 3 / 1 / 1 of 8 |
| Median worst-wave losses: control / `rx` / `rxr` | 4 / 1 / 2 | 3 / 2 / 3.5 |
| Total worker deaths in the 8 games: control / `rx` / `rxr` | 111 / 39 / 43 | 66 / 26 / 43 |
| Paired on worst-wave losses (better / worse / equal), `rx` | 8 / 0 / 0 | 4 / 3 / 1 |
| Paired on worst-wave losses (better / worse / equal), `rxr` | 8 / 0 / 0 | 2 / 4 / 2 |
| Median idle worker-seconds: control / `rx` / `rxr` | 10.35 / 108.9 / 172.95 | 6.98 / 181.4 / 115.1 |
| Median worker-orders per game: control / `rx` / `rxr` | 8.5 / 69 / 58 | 9 / 39.5 / 38.5 |
| Most orders for one worker, any game: control / `rx` / `rxr` | 2 / 11 / 10 | 4 / 6 / 7 |
| A to B to A reversals, 8 games: control / `rx` / `rxr` | 0 / 50 / 39 | 0 / 16 / 5 |
| Income after wave 1, median candidate / control: `rx` | 865 / 965 = **0.896** | 1125 / 1197.5 = 0.939 |
| Income after wave 2 (30 s window), `rx` | 475 / 450 = 1.056 | 555 / 850 = **0.653** |
| Income after wave 1, `rxr` | 895 / 965 = 0.927 | 1105 / 1197.5 = 0.923 |
| Income after wave 2, `rxr` | 517.5 / 450 = 1.150 | 797.5 / 850 = 0.938 |
| **Gate, `aggressive_s5_rx`** | **FAIL** (3 of 8; income after wave 1 0.896) | **FAIL** (1 of 8; income after wave 2 0.653) |
| **Gate, `aggressive_s5_rxr`** | **FAIL** (0 of 8) | **FAIL** (1 of 8) |

What this says. **Deaths:** on Skai `rx` cuts the worst-wave losses in all 8 games (control fails the loss check 8 of 8, `rx` passes 8 of 8) and the total from 111 to 39. On Water the control already passes the loss check on all 8 seeds (these fresh seeds are milder than the first round's: median 3 against 2), and `rx` does not improve it: 4 games better, 3 worse, one equal, and it fails the check twice (games 3 and 7 lose 4 in one wave; the control loses 1 and 3 there). The total falls from 66 to 26 because it also counts the control's deaths outside the worst window. **Defence nearby:** on Skai `rx` gives exactly the control's result on every seed (both pass games 1, 3, 4); on Water it differs (the control passes games 2, 6, 7, `rx` passes game 5), so the result moves with the game's course but not in `rx`'s favour: it is not an evacuation matter (part B). **Income:** `rx` is at 0.896 on Skai after wave 1 (the bar is 0.90) and on Water at 0.653 after wave 2 (the window is only 30 s long). **Idle:** 10 times the control on Skai and 26 times on Water; the fix halved it on the traced game but not on fresh seeds. **Reversals:** still 50 in 8 Skai games (none in the control).

### 3. Side effects

**The response suite, seed 1234, all 10 scenarios** (`dotnet $H --data rts/data --response --profile <id>`)

| Scenario | `aggressive_s5` | `aggressive_s5_rx` | `aggressive_s5_rxr` |
|---|---|---|---|
| roc_rush_skai | PASS (19 AA units) | PASS (16) | PASS (16) |
| roc_rush_water | PASS (2) | PASS (4) | PASS (3) |
| mass_pummeler_skai | FAIL (-0.226) | FAIL (-0.094) | FAIL (-0.195) |
| mass_pummeler_water | FAIL (-0.036) | FAIL (-0.086) | FAIL (-0.031) |
| mass_windrunner_skai | PASS (1.667) | PASS (1.310) | PASS (1.160) |
| mass_windrunner_water | PASS (1.675) | PASS (2.600) | PASS (1.132) |
| worker_raid_skai | FAIL (4, no defence) | FAIL (1, no defence) | FAIL (2, no defence) |
| worker_raid_water | PASS (3, defence yes) | **FAIL** (4 lost, no defence) | **FAIL** (2 lost, no defence) |
| turtle_skai | FAIL (45 supply lost) | FAIL (45) | FAIL (45) |
| turtle_water | PASS (14) | PASS (12) | PASS (12) |
| Total | 6 of 10 | 5 of 10 | 5 of 10 |

One scenario flips from pass to fail for each candidate, the same one (`worker_raid_water`); none flips the other way. The first round's `roc_rush_water` flip for `rx` is gone (now 4 anti-air units). Single seed 1234, not guard-checked.

**Ladder, `prototype_1v1`, 24 mirror games per candidate** (`aggressive_s5` is baseline A, the candidate is B; 12 Skai mirror and 12 Water mirror; seats by the ladder's rule; base seed 6083519274027, the gate's fresh base, so 0 of 24 derived seeds collide; this is a different base from the first round's ladder, so the 9 and 10 wins of the first round are not a paired comparison)

```bash
dotnet $H --data rts/data --ladder --profile-a aggressive_s5 --profile-b <aggressive_s5_rx|aggressive_s5_rxr> --games 12 --maps prototype_1v1 --matchups skai_vs_skai,water_vs_water --seed 6083519274027 --jobs 4 --out $S/ladder/<profile>
```

| Candidate | Cell | Games | Candidate wins | Median end tick (seconds) |
|---|---|---:|---:|---|
| `aggressive_s5_rx` | Skai mirror | 12 | 8 | 11810.5 (590.5 s) |
| | Water mirror | 12 | 8 | 11648.5 (582.4 s) |
| | All | 24 | **16** | 11745 (587.3 s) |
| `aggressive_s5_rxr` | Skai mirror | 12 | 6 | 10823.5 (541.2 s) |
| | Water mirror | 12 | 2 | 12119 (605.9 s) |
| | All | 24 | **8** | 11334.5 (566.7 s) |

`rx`: `LADDER ... wins=16 fraction=0.667 ... bar=0.650 FAIL` (the harness's own verdict line; its bar is not met although 0.667 is above 0.65), effect +16.7 points, interval [-5.4, +34.4], `NO_MEASURABLE_EFFECT` (p = 0.15), 24 distinct games. `rxr`: 8 wins, fraction 0.333, effect -16.7, interval [-34.4, +5.4], `NO_MEASURABLE_EFFECT` (p = 0.15). With 24 games and an interval that wide, the honest reading is "no measurable effect" for both: `rx` is not shown to be better or worse than the baseline (the first round's old rule won 9 of 24 on another base seed; that is 9 against 16 for two different rules on two different seed sets, which says mostly how much 24 games move).

Idle time and commands per ladder game come from `--trace` of the same 48 games (same seeds and seats, checked: the game seed in each trace header equals the ladder record's; 30 s samples, so idle worker-seconds are idle workers at each sample times 30; "gather" and "move" are all gather and move_unit commands of that player, not only evacuations). Medians over the 24 games, candidate / baseline in the same game:

| Candidate | Idle worker-seconds | Gather commands | Move commands |
|---|---|---|---|
| `aggressive_s5_rx` | 690 / 165 | 166 / 76.5 | 444 / 408.5 |
| `aggressive_s5_rxr` | 675 / 165 | 142 / 67 | 477 / 354 |

By cell, candidate / baseline idle worker-seconds: `rx` Skai mirror 630 / 180, Water mirror 720 / 165; `rxr` Skai 450 / 135, Water 750 / 195. The candidates idle about four times as long as the baseline in ordinary games (the first round: three to four) and give about twice the gather commands.

## Part B: why no tower stands near a raided base (observation only, no decision changed)

### What the check requires

`ResponseChecks.Raid`, part 1 (`rts/tools/BalanceHarness/ResponseChecks.cs`), in both worker-raid scenarios (`defence_by_seconds` 330, `defence_radius_tiles` 10, wave spawn point (23, 23), from `ai_eval.json` and the scripts). Read the sample taken at or before 330 s (samples are one per second, so the 330 s sample), take the AI's own **complete drop-offs** (a depot, or an HQ that is Rooted: `EconomyRules.IsDropOff`), pick the one **nearest the point where the opponent's raiders spawn**, (23, 23) (ties: lowest ID), and pass if **any own static defence in any state (complete or under construction, anywhere on the map)** has its centre within 10 tiles of that drop-off's centre. So "the raided base" in the check's name is simply "the drop-off nearest the spawn at that second": if the depot has been destroyed and not yet rebuilt it is the HQ; a defence anywhere else does not count; a defence that is still being built counts. A wall does not count unless it is a static defence in the data (none was seen).

### Every condition under which the AI declines to build a defence at a raided drop-off

From `rts/src/Ai/AiBrain.cs` (`StaticDefence`, `UpdateRaids`, `BuildDefence`, `TryBuild`, `WithinValueCap`, `TryFindDefenceSite`). `aggressive_s5` has `use_static_defence` true, `static_defence_after_raids` 1, `static_defence_max_per_base` 2, `raided_window_seconds` 120, `raided_gap_seconds` 20, `raid_min_supply` 3, `defend_radius_tiles` 12, `static_defence_max_value_share` 0.15, site rings 2 to 4, `field_max_distance_tiles` 10, `build_retry_seconds` 5, `use_budget_queues` false, `use_threat_defence` false, `use_raid_response` false.

| Code written by the observation | Condition | Applies to `aggressive_s5`? |
|---|---|---|
| (rule off) | `use_static_defence` false | no |
| (no raid is logged) `no_raid_logged` | `UpdateRaids` logs a raid at a Rooted HQ or complete depot only when the visible enemy army units within `defend_radius_tiles` (12) of it have supply of at least `raid_min_supply` (3), plus 1 for a hit on an own unit there, and no raid was logged there in the last `raided_gap_seconds` (20). Raiders seen only from farther away log nothing. | yes |
| `no_raid_in_window` | The log holds fewer than `static_defence_after_raids` (1) raid starts in the last `raided_window_seconds` (120) | yes |
| `defence_cap_zero` | `static_defence_max_per_base` is 0 | no (2) |
| `defence_under_construction` | Any own static defence under construction anywhere (the rule builds one at a time, for the whole base set) | yes |
| `defences_at_cap` | Own static defences (complete or under construction, **including the one the opening build order places**) within `field_max_distance_tiles` (10) of the drop-off are already at `static_defence_max_per_base` (2) | yes |
| `value_cap` | The value of all own static defences (any state, anywhere) plus the one that would be built is above `static_defence_max_value_share` (0.15) times the value of the own complete army units. **When this fires the rule stops its loop: drop-offs later in ID order are not looked at in this think** | yes |
| `no_defence_fits` | No faction static defence with a weapon (for a raid build the layer list is empty, so any) | no seen |
| `no_defence_site` | No tile passes `IsGoodSite` on rings 2 to 4 around the drop-off, on its height layer | none seen |
| `tech_missing` | The defence's requirements are not met | none seen |
| `retry_wait` | The same structure was tried less than `build_retry_seconds` (5) ago | none seen |
| `no_supply` | `HasSupply` is false (static defences cost supply) | yes (Water, 6 to 24 thinks) |
| `money_short` | The common or rare stock minus reservations is below the cost (the cost is then reserved while workers earn) | none seen |
| `no_builder` | No own worker without a build order | none seen |
| `site_unexplored_builder_sent` | The site tile is unexplored: a worker is sent to look, nothing is built this think | none seen |
| `command_refused` | The build command could not be emitted | none seen |
| `queue_blocked`, `budget_share_cap` | Budget-queue rules (`use_budget_queues`, `budget_defence_max_spend_share`) | no (queues off) |
| `not_reached_after_value_cap`, `not_reached_after_build_order` | The loop did not get to this drop-off in this think: it stopped at an earlier one (ascending ID, so the HQ first) on `value_cap`, or the earlier one ordered a tower (one order per think) | yes |
| (step 3, HQ only) `no_unanswered_layer`, `defences_at_cap`, or the build codes | The separate rule for a layer of the enemy model that nothing answers | `no_unanswered_layer` on every think |

Not part of this table: the build order's tower (`skai.perch_tower` / `water.coral_turret`, "at_supply_used": 12) is placed by the structure rule, not by rule SD, and the reactive paths that are off in `aggressive_s5` (`use_raid_response`, `use_threat_defence`).

### How the refusals are made observable

A write-only value, no decision reads it: `AiMemory.DefenceRefusals` (per own drop-off: the think tick, the code of the raid step and, for the HQ, the code of step 3), written by `AiBrain.StaticDefence` and `TryBuild` (a private `_buildRefusal` string set by a `Refuse(...)` helper in each `return false`), documented as not hashed. `--raid-trace` prints, per think and per own drop-off, one `defence_refusal` line (tick, drop-off, position, reason, step 3 code, raid-log entries) and one `static_defences` line whenever the AI's own static defences or complete drop-offs change. Nothing else in the trace changed.

**It changes no command.** (1) `RefusalObservation_ChangesNoCommand` (in `RaidTraceTests`): the full seed-1234 Skai worker-raid game of `aggressive_s5` (game seed 2316436243785421356) ends in state hash `b400666c894e6aa2`, the hash the build **before** the observation produced (checked with the harness copy of commit `9cf347d`), traced or not. (2) Re-run with the pinned scripts: seeded games 0 of both raid scripts (base 1234) give final hashes `b400666c894e6aa2` (Skai) and `9fe799e26110b037` (Water) with the old and with the new harness. (3) Also the whole existing suite (below). Test DR-1 in `AiRaidDefenceTests` checks the memory entries; `ShortRaid_WritesDefenceRefusalLines` checks the trace lines.

### The 16 gate games of the last round (unchanged `aggressive_s5`, base seed 4417268905531)

```bash
# per game: scratch copy of rts/data with only the script's seed line replaced by the derived seed (the seeds of the first round's seeded run), then
dotnet $H --data <copy> --response --profile aggressive_s5 --only response_worker_raid_<skai|water>.json --raid-trace <file>
```

The check was recomputed from the trace (nearest complete drop-off to (23, 23) at the last change before 330 s, any static defence within 10 tiles) and agrees with the harness's check line on all 16 games. "Thinks" are the AI's thinks (0.5 s) between the first hit on a worker (the earlier of the two waves) and 330 s, about 410 for a first hit at 124 s. The last two columns give the reasons at the drop-off the check judges and at the HQ.

| Game | First hit (s) | Check passed | Drop-off the check judges (ID at x, y) | Refusal reasons there, thinks between first hit and 330 s | Reasons at the HQ, same span |
|---|---|---|---|---|---|
| skai 0 | 124.65 | no | 97 at 37.5, 20.5 | not_reached_after_value_cap 78 | value_cap 362, no_raid_logged 48 |
| skai 1 | 120.05 | yes | 1 at 12.5, 12.5 | value_cap 396, no_raid_logged 13, no_raid_in_window 10 | value_cap 396, no_raid_logged 13, no_raid_in_window 10 |
| skai 2 | 124.65 | no | 95 at 37.5, 20.5 | not_reached_after_value_cap 90 | value_cap 362, no_raid_logged 48 |
| skai 3 | 120.05 | yes | 1 at 12.5, 12.5 | value_cap 385, no_raid_in_window 21, no_raid_logged 13 | value_cap 385, no_raid_in_window 21, no_raid_logged 13 |
| skai 4 | 124.65 | no | 95 at 37.5, 20.5 | not_reached_after_value_cap 90 | value_cap 362, no_raid_logged 48 |
| skai 5 | 120.05 | yes | 1 at 12.5, 12.5 | value_cap 406, no_raid_logged 13 | value_cap 406, no_raid_logged 13 |
| skai 6 | 122.65 | yes | 1 at 12.5, 12.5 | value_cap 414 | value_cap 414 |
| skai 7 | 124.55 | no | 1 at 12.5, 12.5 | value_cap 370, no_raid_in_window 32, no_raid_logged 8 | value_cap 370, no_raid_in_window 32, no_raid_logged 8 |
| water 0 | 120.05 | no | 27 at 27.5, 13.5 | not_reached_after_value_cap 313, defence_under_construction 42, value_cap 38, not_reached_after_build_order 26 | value_cap 313, defence_under_construction 42, no_raid_logged 38, no_supply 24, ordered 2 |
| water 1 | 120.05 | no | 27 at 27.5, 13.5 | not_reached_after_value_cap 300, value_cap 64, defence_under_construction 39, not_reached_after_build_order 16 | value_cap 300, defence_under_construction 39, no_raid_logged 38, no_raid_in_window 26, no_supply 15, ordered 1 |
| water 2 | 120.05 | no | 27 at 27.5, 13.5 | not_reached_after_value_cap 300, value_cap 64, defence_under_construction 39, not_reached_after_build_order 16 | value_cap 300, defence_under_construction 39, no_raid_logged 38, no_raid_in_window 26, no_supply 15, ordered 1 |
| water 3 | 137.55 | no | 27 at 27.5, 13.5 | value_cap 345, no_raid_in_window 39 | no_raid_logged 384 |
| water 4 | 135.2 | yes | 1 at 12.5, 12.5 | value_cap 389 | value_cap 389 |
| water 5 | 162.1 | no | 28 at 27.5, 13.5 | not_reached_after_value_cap 313, defence_under_construction 16, not_reached_after_build_order 6 | value_cap 313, defence_under_construction 16, no_supply 5, ordered 1 |
| water 6 | 120.05 | no | 27 at 27.5, 13.5 | not_reached_after_value_cap 300, value_cap 58, defence_under_construction 39, not_reached_after_build_order 16, no_supply 6 | value_cap 300, defence_under_construction 39, no_raid_logged 38, no_raid_in_window 26, no_supply 15, ordered 1 |
| water 7 | 120.05 | no | 27 at 27.5, 13.5 | not_reached_after_value_cap 300, value_cap 64, defence_under_construction 39, not_reached_after_build_order 16 | value_cap 300, defence_under_construction 39, no_raid_logged 38, no_raid_in_window 26, no_supply 15, ordered 1 |

**What the games show.**

- `value_cap` is the reason at the HQ on 5272 of 6514 thinks: Skai failing 89%, Skai passing 96%, Water failing 65%, Water passing 100%. It is not specific to failing games.
- **Passing games (5 of 16: Skai 1, 3, 5, 6 and Water 4).** The drop-off nearest the spawn at 330 s is the HQ (12.5, 12.5): no depot stood in four of them (the raiders destroyed it and it was not rebuilt yet), and in Skai game 6 the depot stood at (43.5, 20.5), farther from (23, 23) than the HQ. The opening tower at (9.5, 13.5) is 3 tiles from the HQ. No tower was ordered by rule SD in any of them.
- **Failing games (11 of 16).** Skai 0, 2, 4: a depot rebuilt at about 290 s at (37.5, 20.5) is the nearest drop-off (14.71 tiles from (23, 23); the HQ is 14.85), 29 tiles from the opening tower; the depot is "not reached" on 78 to 90 thinks because the HQ's `value_cap` ends the loop first. Skai 7: no static defence existed at any time (the opening tower was never placed); `value_cap` at the HQ on 370 thinks. Water 0, 1, 2, 6, 7: the depot at (27.5, 13.5) is nearest; there is no opening tower in these games; rule SD ordered one at the HQ at 226 s (and a second in game 0 at 328 s), placed at (16.5, 14.5), 11.0 tiles from the depot, just outside the radius; the depot is "not reached" on 300 to 313 thinks and the rule says "defence under construction" on 39 to 42. Water 5: the same, with the opening tower and a second one ordered at 321.5 s at (16.5, 15.5), 11.2 tiles away (counts only when within 10). Water 3: the depot is nearest, the opening tower is 18 tiles away, the HQ was never raided (no raid logged there) and the depot itself answered `value_cap` on 345 thinks.
- Rule SD **ordered** a tower in 6 of the 16 games (Water 0, 1, 2, 5, 6, 7), always at the HQ (its raid log has entries) and never at a depot; the depot's own raid log was reached on a think in one game only (Water 3), where the answer was `value_cap`.
- Not recorded: why the opening step placed no tower in Skai 7 and Water 0, 1, 2, 6, 7 (the observation covers rule SD only).

**Summary by reason, faction and result** (thinks between the first hit and 330 s, summed over the games of the row)

| Faction | Check | Games | Reasons at the check drop-off (thinks, summed) | Reasons at the HQ (thinks, summed) |
|---|---|---:|---|---|
| skai | fail | 4 | value_cap 370, not_reached_after_value_cap 258, no_raid_in_window 32, no_raid_logged 8 | value_cap 1456, no_raid_logged 152, no_raid_in_window 32 |
| skai | pass | 4 | value_cap 1601, no_raid_logged 39, no_raid_in_window 31 | value_cap 1601, no_raid_logged 39, no_raid_in_window 31 |
| water | fail | 7 | not_reached_after_value_cap 1826, value_cap 633, defence_under_construction 214, not_reached_after_build_order 96, no_raid_in_window 39, no_supply 6 | value_cap 1826, no_raid_logged 574, defence_under_construction 214, no_raid_in_window 104, no_supply 89, ordered 7 |
| water | pass | 1 | value_cap 389 | value_cap 389 |

**Which reason separates failing from passing games?** None. `value_cap` is the leading reason in both groups. What differs is **which building the check judges**: the HQ in the passing games, a depot in the failing ones (and no tower at all in one), and a depot is never reached while the HQ answers `value_cap` or orders a tower. The `not_reached_*` codes are a consequence of that ordering, not a separate refusal. This is a finding about the loop's order and the value cap together; no rule was changed and no number is proposed.

## Tests

Build: `dotnet build rts/RtsGame.sln -c Release`: 0 warnings, 0 errors.

`dotnet test` in chunks on the final tree (Release, warnings as errors, 0 warnings): `FullyQualifiedName~Sim.Tests.Ai` gave 554 passed (1 h 4 m; the first round's 549 plus RX-11 to RX-14 and DR-1); `FullyQualifiedName!~Sim.Tests.Ai` gave Rts.Sim.Tests 1042 passed (35 m 32 s; 1040 plus the two new harness tests), Rts.Replay.Tests 33 passed, Rts.Net.Tests 33 passed. **1662 passed, 0 failed.** (Part A's tests were also run on their own after the part A commit; the full run is on the part B tree, which contains part A.)

New tests: RX-11 to RX-14 and DR-1 in `AiRaidDefenceTests`; `RefusalObservation_ChangesNoCommand` and `ShortRaid_WritesDefenceRefusalLines` in `RaidTraceTests`. No existing test or pinned hash was edited.

## What was not checked

- Earth and Fire scenarios (the scenario list is pinned by tests, as in the first round).
- A confirmation on a second fresh seed set (the gate failed, so it was not run).
- Margins other than 4, budgets other than 12; the rule applied to Skai and Water only on `prototype_1v1`.
- Why Skai game 7 never placed the opening tower, and who placed which tower in each game beyond rule SD's own orders (the observation covers rule SD and its `TryBuild`; the build-order step is not instrumented).
- The effect of the value cap, the ID-ordered loop, the raid radius or the site rings on the check: they were observed, not varied.
- That the 16 games of part B are the only ones that matter: the base seed is the last round's, and only the unchanged `aggressive_s5` was observed (no candidate).
- Ladder games on other seats or maps, cross-faction games, the `--paired` ladder.
- The Unity side: the candidates are hidden profiles and are not offered in the menu.
- Whether the idle workers could do something useful (a "no safe field" case is still "stand where you are" or "go to the nearest armed structure").

## Recommendation

**Part A: keep `aggressive_s5_rx` as a candidate; do not promote it; drop `aggressive_s5_rxr`.**

- The fix did what it was meant to: fewer orders, fewer reversals, less idle time on the traced game, and income after wave 1 and 2 up on seed 1234. On 8 fresh Skai seeds it still cuts deaths by two thirds (111 to 39) and passes the loss check on all 8.
- It does not pass the gate, and the failure is the same in kind as before: the defence check is not an evacuation matter (part B), income after wave 1 on Skai is again just under the bar (0.896), idle time is still 10 to 26 times the control's, and on Water it is no better than the control on the loss check (4 better, 3 worse) and takes 35% less income after wave 2.
- In ordinary games it is not measurably different from the baseline (16 of 24 wins, interval -5 to +34 points; the first round's rule won 9 of 24 on other seeds), at about four times the idle time.
- `rxr` is again dominated by `rx`: more oscillation on the Skai trace than `rx` has now, 4 of 8 on the Water loss check, 0 of 8 on the Skai defence check, 8 of 24 ladder wins (2 of 12 on Water). Drop it.
- Further evacuation changes are unlikely to move the gate. What is left in the plan is step 3 (defence); part B says where to look first.

**Part B: finding only.** No refusal reason separates the 5 passing from the 11 failing games. The AI's tower-building rule answers `value_cap` at the HQ on 81% of thinks, the HQ comes first in its loop and ends it, and the check judges whichever drop-off stands nearest the spawn at 330 s (the HQ only when no depot stands nearer). Nothing was changed and no number is proposed.
