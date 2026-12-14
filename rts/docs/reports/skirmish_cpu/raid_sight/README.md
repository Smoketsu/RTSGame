<!-- rts/docs/reports/skirmish_cpu/raid_sight/README.md: "warn on sight" experiment of skirmish CPU plan step 2: change, trace, gate, side-effect checks. -->
# Warn on sight: the first behaviour experiment of plan step 2

[Plan, step 2](../PLAN.md) · [Evidence: raid_trace](../raid_trace/README.md) · Branch `review/raid-sight` · Nothing was tuned after seeing results. Nulls are reported as nulls.

## Result in one paragraph

Warning on sight does what it was built to do on the traced scenario: with `aggressive_s5_rs` the first evacuation order comes 0.40 s after the first raider is seen (123.50 s) instead of after a hit, and the first wave kills no worker at all (the other variants lose 5 to 9). It does not pass the plan's gate. On 8 fresh seeds both raid checks pass on 1 of 8 (Skai) and 0 of 8 (Water); the unchanged CPU passes 0 of 8 and 4 of 8. Skai loses fewer workers (6 seeds better, 2 worse) but still does not build the defence in time, and income holds. Water gets worse (0 better, 3 worse): on some seeds the CPU sends every worker home and they stand idle for about 5 minutes of worker-time. In 24 ordinary mirror games the candidate wins 1. A control that only switches on the existing `use_raid_workers` wins 2 of 24, so the lost ordinary games come from the existing evacuation rules, not from the sight warning.

## What changed

| File | Change |
|---|---|
| `rts/src/Ai/AiProfile.cs` | Two optional keys, `use_raid_sight_warning` (bool, absent = false) and `raid_sight_margin_tiles` (0 to 20 tiles, absent = 0), parsed like `use_defence_hold` and `fight_kite_factor`; `use_raid_sight_warning` true needs `use_raid_workers` true; both added to the allowed-keys list. Properties `UseRaidSightWarning`, `RaidSightMarginTiles`. |
| `rts/src/Ai/AiBrainRaids.cs` | New `SightWarning` step inside `Raids()`, run after hits and losses are turned into raids and before closed fields are computed. |
| `rts/data/ai/aggressive_s5_rs.json` | New candidate: `aggressive_s5` with `use_raid_workers` true, `use_raid_sight_warning` true, `raid_sight_margin_tiles` 4, no `skirmish_difficulty`. |
| `rts/tests/Sim.Tests/Ai/AiRaidDefenceTests.cs` | Tests RSW-1 to RSW-7. |
| `rts/tests/Sim.Tests/Ai/AiProductionTests.cs` | Test RSW-8 (same 4000-tick game twice, same hash); `Off1_ProfilesCarryTheOldValues` now expects `use_raid_workers` true for `aggressive_s5_rs` as well. |
| Profile-list tests (`AiOpeningTests`, `AiVarietyTests`, `AiFightTests`, `AiEarthAbilityTests`, `AiAirFloorTests`, `AiKiteCorrectionTests`) | `aggressive_s5_rs` added to the lists of profiles that are copies of `aggressive_s5`. |

Why optional keys: the neighbouring `use_raid_*` keys are required in every profile, but the newest switches (`use_defence_hold`, `fight_kite_factor`) are optional and only the candidate carries them. That leaves the other 32 profile files untouched, so "switch off is byte-identical" holds by construction (a profile without the key never reaches the new code).

**The rule.** With the switch on, once per think and per own drop-off that has no raid yet: look at own gathering workers (ascending ID) and then served fields (ascending index). A site belongs to the nearest own drop-off within `defend_radius_tiles` (12). If a visible enemy armed unit (team vision only, `IsArmy` with a weapon) is within its own weapon range plus `raid_sight_margin_tiles` of the site, store a raid at that drop-off with the current tick and the site position, exactly the record a first hit would write. Field closing, evacuation and the response then run as today. Only that drop-off's raid is created, so fields near other drop-offs stay open (test RSW-4). Destination rule unchanged.

**Margin.** 4 tiles, chosen before any run: a Windrunner (range 4, speed 3.5 tiles/s) covers about 3.5 tiles in the time between two thinks plus the order. It was not changed afterwards.

**Limits of the rule as built.** An existing raid at a drop-off is not refreshed or moved by sightings (hits and the existing "raiders still visible" rule keep it alive). The weapon-range test ignores whether the weapon can hit the worker's layer.

## Measurements

All commands run from the repository root after `dotnet build rts/RtsGame.sln -c Release -v q`; `H` below is `rts/build/bin/Rts.Tools.BalanceHarness/Release/net8.0/Rts.Tools.BalanceHarness.dll`. Scratch data (outside the repository): `<scratch>/raid_sight`.

### 1. The trace on seed 1234 (Skai raid scenario)

```bash
dotnet $H --data rts/data --response --profile aggressive_s5    --only response_worker_raid_skai.json --raid-trace $S/t_s5.jsonl
dotnet $H --data $S/w      --response --profile aggressive_s5    --only response_worker_raid_skai.json --raid-trace $S/t_w.jsonl   # $S/w = copy of rts/data, only use_raid_workers true in aggressive_s5.json
dotnet $H --data rts/data --response --profile aggressive_s5_rs --only response_worker_raid_skai.json --raid-trace $S/t_rs.jsonl
```

The first two rows reproduce the raid_trace report (worst wave 4 and 6; 13 deaths with the same cause counts).

**First-death timeline, wave 1 (120 s), seconds of game time**

| Event | `aggressive_s5` | `aggressive_s5` + `use_raid_workers` | `aggressive_s5_rs` |
|---|---|---|---|
| Wave spawns | 120.00 | 120.00 | 120.00 |
| First raider visible near a drop-off | 123.10 | 123.10 | 123.10 |
| First evacuation by the raid rule | none (rule off) | 125.00: 3 workers to (10.5, 7.5), two already inside raider reach | 123.50: 2 workers to (10.5, 7.5), none in reach; then 124.00: 1 more |
| First hit on a worker | 124.65 (worker 36) | 124.65 (worker 36) | 180.30 (worker 43) |
| First worker death | 125.60 (worker 36, gathering) | 125.95 (worker 36, walking) | none in this wave |
| Defender in weapon range of a raider | 128.70 | 127.45 | 128.75 |
| Deaths in this wave | 9 | 5 | 0 |

**Wave 2 (240 s)**

| Event | `aggressive_s5` | + `use_raid_workers` | `aggressive_s5_rs` |
|---|---|---|---|
| First raider visible near a drop-off | 240.0 (left over from wave 1) | 258.85 | 240.70 |
| First hit on a worker | 289.00 | 240.75 | 245.45 |
| First worker death | 289.60 | 240.75 | 261.40 |
| Deaths in this wave | 4 | 8 | 7 |

In `aggressive_s5_rs` the wave-2 deaths are workers at the far depot (about 25 to 34, 11 to 19). The raid rule first ordered them away at 260.0 (9 workers to (40.5, 22.5), 2 already inside reach, all 9 on a line through reach), 20 s after the wave arrived; the raiders had not been seen at that depot earlier. This is the far-depot blindness the raid_trace report described, and a sighting rule cannot fix it.

**Deaths by cause** (same rules as the raid_trace report)

| Variant | Deaths (both waves) | Never ordered away (defender in range) | Left too late | Crossed the raiders | Other | Worst wave (harness check) |
|---|---:|---:|---:|---:|---:|---:|
| `aggressive_s5` | 13 | 6 (4) | 0 | 5 | 2 | 4 |
| + `use_raid_workers` | 13 | 4 (0) | 2 | 4 | 3 | 6 |
| `aggressive_s5_rs` | 7 | 0 (0) | 2 | 5 | 0 | 6 |

Other wave figures (idle worker-seconds in the wave window, wave 1 / wave 2; common income in the 60 s before / during / after): `aggressive_s5` 10.2 / 0.15 and 850 / 940 / 965, then 965 / 890 / 450; + `use_raid_workers` 10.65 / 0.1 and 850 / 925 / 600, then 600 / 325 / 130; `aggressive_s5_rs` 10.15 / 0.0 and 850 / 915 / 750, then 750 / 305 / 190. The wave-2 "after" window is only 30 s long in all runs (the scenario ends at 330 s). All three fail both raid checks on this seed (no defence nearby; worst wave 4, 6, 6 against a limit of 3).

### 2. The gate on fresh seeds

**Seeds.** The response runner plays game g of a scenario with match seed `SeedDerivation.GameSeed(B, map ID, script file stem, g)`. I used base seed B = 5290317746113 (`--seeds 8 --seed 5290317746113`), games 0 to 7, scripts `response_worker_raid_skai` and `response_worker_raid_water`, map `prototype_1v1`. Freshness check (a throwaway script that re-implements `GameSeed`, kept in the scratch folder): I collected every integer of 4 or more digits on any line mentioning "seed" in `rts/docs`, `rts/tools`, `rts/tests` and `ai_eval.json` (27,114 numbers), derived games 0 to 71 of both scripts for each as a base, and added each raw number and 1234 as a literal seed: 1.9 million seeds. None of the 16 seeds used here is among them. A plain choice such as 20261214 would have failed: 16 of its 16 seeds collide, because it differs from 20261213 only in the low bits. The seed 1234 is spent and not used.

```bash
dotnet $H --data rts/data --response --profile <aggressive_s5 | aggressive_s5_rs> --seeds 8 --seed 5290317746113 --jobs 4 --only response_worker_raid_<skai|water>.json --out <file>
```

The harness only writes the trace for a single game, so the idle and income columns come from 32 single runs on scratch data copies in which only the script's `seed` line was replaced by the derived seed (the runner replaces the script seed by the match seed in exactly this way). All 32 RESPONSE lines from those runs are identical to the lines of the seeded runs above (checked with `cmp`).

Reading the table: "checks" is both existing raid checks (`d` = no defence near the raided base, `l` = more than 3 workers lost in a wave). Idle = worker-seconds idle in the two wave windows added together. Income = common income in the 60 s after wave 1 / the 30 s that remain after wave 2.

**Skai** (`aggressive_s5` = control, `rs` = candidate)

| g | Worst wave losses control / rs | Defence nearby control / rs | Both checks control / rs | Idle worker-s control / rs | Income after wave 1 / wave 2 control | Income rs |
|---|---|---|---|---|---|---|
| 0 | 4 / 6 | no / no | fail / fail | 10.35 / 10.15 | 965 / 450 | 750 / 190 |
| 1 | 4 / 6 | no / no | fail / fail | 10.35 / 10.15 | 965 / 450 | 750 / 190 |
| 2 | 5 / 2 | yes / no | fail / fail | 15.85 / 10.8 | 945 / 430 | 900 / 560 |
| 3 | 5 / 1 | no / no | fail / fail | 0.4 / 17.5 | 990 / 450 | 1140 / 665 |
| 4 | 5 / 2 | no / yes | fail / **pass** | 0.45 / 10.85 | 945 / 445 | 925 / 620 |
| 5 | 6 / 1 | yes / no | fail / fail | 5.0 / 9.8 | 995 / 465 | 920 / 645 |
| 6 | 6 / 1 | yes / no | fail / fail | 0.5 / 8.65 | 995 / 450 | 920 / 755 |
| 7 | 5 / 1 | yes / no | fail / fail | 15.85 / 32.25 | 945 / 425 | 910 / 440 |

**Water**

| g | Worst wave losses control / rs | Defence nearby control / rs | Both checks control / rs | Idle worker-s control / rs | Income after wave 1 / wave 2 control | Income rs |
|---|---|---|---|---|---|---|
| 0 | 3 / 3 | yes / no | pass / fail | 11.95 / 348.0 | 985 / 450 | 785 / 110 |
| 1 | 2 / 4 | yes / no | pass / fail | 26.0 / 53.85 | 1610 / 1090 | 1215 / 715 |
| 2 | 3 / 3 | no / no | fail / fail | 8.95 / 351.3 | 985 / 450 | 785 / 325 |
| 3 | 1 / 7 | yes / yes | pass / fail | 41.5 / 42.4 | 1610 / 1180 | 610 / 235 |
| 4 | 3 / 3 | yes / no | pass / fail | 11.95 / 348.0 | 985 / 450 | 785 / 110 |
| 5 | 3 / 3 | no / no | fail / fail | 8.95 / 351.3 | 985 / 450 | 785 / 325 |
| 6 | 2 / 2 | no / no | fail / fail | 5.8 / 21.8 | 1135 / 860 | 955 / 780 |
| 7 | 2 / 6 | no / no | fail / fail | 0.5 / 12.25 | 1135 / 860 | 1310 / 460 |

Some seeds play identical games at metric level (Skai 0 and 1; Water 0 and 4, 2 and 5), because the seed only changes the AI's opening draw and these pairs drew the same openings. Their state hashes differ, so they are 8 distinct simulations, but there are fewer than 8 independent behaviours: 7 per Skai arm and 6 per Water arm.

**Gate** (the plan's proposal, unchanged: both raid checks pass on at least 6 of 8 seeds per faction, and median common income in the minute after each wave at least 90% of the unchanged CPU on matched seeds)

| | Skai | Water |
|---|---|---|
| Both checks pass, control | 0 of 8 | 4 of 8 |
| Both checks pass, `aggressive_s5_rs` | 1 of 8 | 0 of 8 |
| Loss check alone, control / rs | 0 of 8 / 6 of 8 | 8 of 8 / 5 of 8 |
| Defence-nearby check alone, control / rs | 4 of 8 / 1 of 8 | 4 of 8 / 1 of 8 |
| Median worst-wave losses, control / rs | 5 / 1.5 | 2.5 / 3 |
| Paired on losses (rs better / worse / equal) | 6 / 2 / 0 | 0 / 3 / 5 |
| Median idle worker-seconds, control / rs | 7.7 / 10.5 | 10.5 / 200.9 |
| Income after wave 1, median rs / control | 915 / 965 = 0.95 | 785 / 1060 = 0.74 |
| Income after wave 2 (30 s window), median rs / control | 590 / 450 = 1.31 | 325 / 655 = 0.50 |
| **Gate** | **FAIL** (1 of 8 checks; income passes) | **FAIL** (0 of 8; income fails both waves) |

What this says: in Skai the sight warning cuts worst-wave losses in 6 of 8 seeds and the loss check goes from 0 to 6 passes, but the defence-nearby check goes from 4 to 1 (the tower is not up by 330 s on 3 more seeds than before; the cause was not investigated), so both checks together pass once. In Water the loss check was already passing 8 of 8 for the control and the candidate makes it worse, and the idle figures show it: seeds 0, 2, 4 and 5 idle about 350 worker-seconds each (control 9 to 12). The trace of seed 0 shows the mechanism: at 268.5 s the CPU orders 12 workers to its HQ (no field is open) and they stand idle while raiders stay in view (316 worker-seconds in the wave-2 window); the other three seeds were not read at order level, which is the "mass idling that can look like success" the plan warned about, here without even the success.

### 3. Side effects

**The response suite, default seed, all 10 scenarios** (`dotnet $H --data rts/data --response --profile <id>`; the third column is a scratch copy with only `use_raid_workers` on, to separate the sight rule from the existing evacuation rule)

| Scenario | `aggressive_s5` | `aggressive_s5_rs` | `aggressive_s5` + `use_raid_workers` only |
|---|---|---|---|
| roc_rush_skai | PASS (19 AA units) | PASS (13) | PASS (16) |
| roc_rush_water | PASS | PASS | PASS |
| mass_pummeler_skai | FAIL (share gain -0.226) | FAIL (-0.149) | FAIL (-0.462) |
| mass_pummeler_water | FAIL (-0.036) | FAIL (-0.096) | FAIL (-0.036) |
| mass_windrunner_skai | PASS (ratio 1.667) | PASS (2.833) | PASS (1.267) |
| mass_windrunner_water | PASS (1.675) | PASS (1.943) | PASS (1.541) |
| worker_raid_skai | FAIL (worst wave 4) | FAIL (6) | FAIL (6) |
| worker_raid_water | PASS (3, defence yes) | **FAIL** (3, no defence) | PASS (0 lost, defence yes) |
| turtle_skai | FAIL (45 supply lost) | FAIL (45) | FAIL (45) |
| turtle_water | PASS (14) | **FAIL** (17, limit 16) | PASS (14) |
| Total | 6 of 10 | 4 of 10 | 6 of 10 |

Two scenarios flip from pass to fail with `aggressive_s5_rs` and not with the workers switch alone (`worker_raid_water` and `turtle_water`); no scenario flips the other way. Metrics move in 7 of 10 scenarios (any change to the raid rules changes the whole game after the first raid), and these are single seed-1234 games, so only the two flips are worth noting. Not guard-checked with `--response-guard` (single seed).

**Ladder, `prototype_1v1`, 24 games `aggressive_s5_rs` (B) against `aggressive_s5` (A)**, 12 Skai mirror and 12 Water mirror, seats alternated by the ladder's rule, base seed 5290317746113 (checked fresh the same way as above: 0 of 24 seeds collide):

```bash
dotnet $H --data rts/data --ladder --profile-a aggressive_s5 --profile-b aggressive_s5_rs --games 12 --maps prototype_1v1 --matchups skai_vs_skai,water_vs_water --seed 5290317746113 --jobs 4 --out $S/ladder
```

| Cell | Games | Candidate wins | Median end tick (seconds) |
|---|---:|---:|---|
| Skai mirror | 12 | 0 | 10562 (528 s) |
| Water mirror | 12 | 1 | 11601 (580 s) |
| All | 24 | 1 | 10872.5 (544 s) |

`LADDER ... wins=1 fraction=0.042 ... FAIL`; effect -45.8 points, interval [-49.9, -28.8]; the determinism spot check re-ran 2 games with 0 mismatches. The candidate does lose ordinary games, which is the failure the experiment was asked to look for. **Attribution control** (not requested, cheap, and it changes the reading): the same ladder with a scratch profile `aggressive_s5_wk` (aggressive_s5 with only `use_raid_workers` true, no sight warning) wins 2 of 24 (Skai 2 of 12, Water 0 of 12), median end tick 12046 (602 s). So the ordinary-game loss is already there with the existing evacuation rules; the sight warning is not what causes it, and cannot be shown to add to it with 24 games. Command: same as above with `--data $S/w2 --profile-b aggressive_s5_wk`.

Evacuation orders and idle worker-seconds per ladder game were **not** counted: the raid trace attaches only to a single response scenario, and counting in ladder games would need a harness change.

## Tests

`dotnet test` in two chunks, Release, warnings as errors, 0 warnings: `FullyQualifiedName!~Sim.Tests.Ai` gave Rts.Replay.Tests 33 passed, Rts.Net.Tests 33 passed, Rts.Sim.Tests 1040 passed (30 m 37 s); `FullyQualifiedName~Sim.Tests.Ai` gave 539 passed (59 m 49 s). 1645 passed, 0 failed.

New: RSW-1 sighting opens the raid in the sighting tick's think, before any hit, and orders the workers off the closed fields; RSW-2 switch off (absent, or false with another margin) gives identical intents and raid memory; RSW-3 a seen raider outside weapon range plus margin opens nothing (workers see 8 tiles, so with margin 4 every raider a worker can see is inside reach; the outside case is margin 0 against a raider 6 tiles away, and the same raider with margin 4 opens the raid); RSW-4 a sighting at the depot makes the depot's raid only, and fields 0 and 1 at the HQ stay open; RSW-5 the key without `use_raid_workers` fails to load; RSW-6 the same sighting twice gives the same result; RSW-7 `aggressive_s5_rs` differs from `aggressive_s5` only in the id, the missing `skirmish_difficulty`, `use_raid_workers` and the two new keys, and no other shipped profile has the switch; RSW-8 a 4000-tick Skai against Water game with the candidate on both seats, played twice, gives the same commands, draws and state hash. The off-path pins (every existing test and hash) were not edited.

## What was not checked

- Earth and Fire scenarios (they do not exist yet).
- Any seed other than the 8 per faction, and the confirmation on a second fresh set that the plan asks for; the gate failed, so it was not run.
- Margins other than 4, other destinations, and a version that opens the raid on a sighting but leaves the existing "raid expires after 10 s" rule alone for longer: nothing was tuned.
- Whether the idle workers on Water are caused by the sighting reaching the existing "no open field, go home" rule or by evacuation rule timing alone; the trace shows the order (all 12 workers moved home at 268.5 s on Water seed 0) but a counterfactual was not run.
- Evacuation orders and idle worker-seconds in ladder games (needs a harness change).
- Ladder games with other seats or maps; cross-faction ladder games; the `--paired` ladder.
- The Unity side: the candidate is a hidden profile and is not offered in the menu.
