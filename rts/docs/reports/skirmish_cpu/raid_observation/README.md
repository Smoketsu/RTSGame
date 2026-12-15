<!-- rts/docs/reports/skirmish_cpu/raid_observation/README.md -->
# PR 1: control reproduced, raid observation added (observation only)

Work item 1 of `rts/docs/reports/skirmish_cpu/CLAUDE_IMPLEMENTATION_PLAN.md`. Harness, tests and diagnostic data only: no change under `rts/src`, `rts/data/ai`, `rts/data/tuning`, `rts/data/units`, and no AI decision changed. The base seed `3951846027715` is a spent seed, used here for regression only; no fresh seed was picked and no candidate was evaluated.

## Setup

| Item | Value |
|---|---|
| Base commit (control runs, untouched tree) | `c8905bb` (`origin/main`) |
| Observed tree | the tip of branch `review/cpu-pr1-observe` (this report is in it) |
| SDK | .NET SDK 8.0.134 (`dotnet --version`), Release build, 0 warnings |
| Data digest | content digest `c659d87052519dd5` (the `content_digest` member of every record, identical in every run, control and observed) |
| Map | `prototype_1v1` (all four scripts) |
| Profiles | `aggressive_s5` (historical control), `aggressive_s5_rxdd` (Standard), `aggressive_s5_rxdb` (diagnostic comparison) |
| Base seed, games | `--seed 3951846027715 --seeds 8` (third seed set), `--jobs 2` |
| Raw outputs | outside the checkout: `/tmp/claude-0/-home-user-RTSGame/939578b4-ce89-5084-a935-f29030da5d28/scratchpad/cpu_pr1/` (`a/` control, `b/` observed Skai and Water, `d/` observed Earth and Fire, `e/` Earth and Fire control for Standard, `old/` discarded earlier builds of the observation) |

Derived game seeds (`SeedDerivation.GameSeed(base, "prototype_1v1", script stem, g)`, games 0 to 7; the same for every profile):

- Skai: 5973321372768158007, 16133849310307477281, 12864008497281873592, 15370250270786404520, 17554605539617223017, 7495156287000178274, 6868425725358407084, 10603946852219629357
- Water: 7941664490791760335, 14261563815287871517, 17899327002993413519, 9961638051232944962, 18022160717230527776, 10768554794632994158, 17035730799282399298, 18067646265078349763
- Earth (diagnostic): 4575640441809874757, 16013366488029858091, 12254368589836964092, 13243575617434237820, 3817080276356321428, 13145599544058812774, 8434433489526531935, 12139840657769330821
- Fire (diagnostic): 6397081481565517090, 3909506250870383422, 3854935754664111969, 4402017636505469807, 12857250789869355375, 4235086331698760919, 479796462840351982, 6026702295746336613

## Commands

Build: `dotnet build rts/RtsGame.sln -c Release -v q`. Each run (profile P in the three above, faction F in `skai`, `water`; the observed runs add `--raid-observe`, the Earth and Fire runs use `earth`, `fire`):

```
dotnet run --project rts/tools/BalanceHarness/Rts.Tools.BalanceHarness.csproj -c Release --no-build -- --data rts/data --response --profile P --seeds 8 --seed 3951846027715 --jobs 2 --only response_worker_raid_F.json [--raid-observe] --out <dir>/P-F.json
```

Exit 2 (scenario failures recorded) for every run with a failure, 0 for all-pass runs; no other code occurred.

## Step A: the published control, reproduced before any edit

Run on the untouched tree (commit `c8905bb`). Pass counts are scenarios with both checks passing.

| Profile | Skai published | Skai measured | Water published | Water measured |
|---|---|---|---|---|
| `aggressive_s5` | 1/8 | 1/8 | 1/8 | 1/8 |
| `aggressive_s5_rxdd` | 8/8 | 8/8 | 8/8 | 8/8 |
| `aggressive_s5_rxdb` | 4/8 | 4/8 | 7/8 | 7/8 |

All six match. The published 46/48 versus 8/48 are scripted raid passes, not match wins.

## What was built (`--raid-observe`, off by default)

- `rts/tools/BalanceHarness/RaidObservation.cs`: the observer (pure; reads `RaidFrame` snapshots and the AI's reduced commands). `RaidObserverAdapter.cs`: builds a frame from the simulation after each step and wraps slot 0's controller so its commands are shown to the observer and forwarded unchanged. It reads events, state, the commands the AI submits and the AI team's own vision (`Simulation.Vision`, for "what could the AI see"); it never submits, steps or writes.
- Switch `--raid-observe` (documented in `BatchOptions.Usage`, the `ResponseRunner.cs` header and `rts/tools/BalanceHarness/README.md`; rejected without `--response`). With `--seeds` it adds a `raid_observation` member after `final_hash` in each `--out` record (workers get the switch too); without `--seeds` a `RAID_OBSERVATION <json>` line follows the RESPONSE line. The legacy check `ResponseChecks.Raid`, the RESPONSE line, `parts`, `passed` and `final_hash` are untouched.
- Per wave and per original threatened depot (key `wave|depot`): the depot is the entity ID of the complete own drop-off nearest to a worker with a field assignment, resolved at first exposure (the simulation's own `NearestDropOff` rule). A worker the AI has already re-tasked (no field, for example on a move order) is resolved from where it last had one. `ambiguous` (two equally near) and `no_assignment` (never had a field, or no drop-off stands) are written explicitly. The ID is kept after the depot dies; a replacement building is never credited (a defence completed after the depot's loss, and a deposit at a replacement depot, do not count).
- Timeline per record: first sight by the AI's team (near the depot, and anywhere), first exposure, first build order, first foundation, first completion, first eligible target and first shot of a completed defence, first evacuation order, first deposit by an evacuated worker, first resumed deposit at the depot and the longest deposit gap; workers exposed, killed (with ticks), building, idle or moving, gathering or carrying, evacuated; completed defences covering the depot (within `defence_radius_tiles`) at exposure, at the legacy deadline and at the end of the wave period, counting only those that can target a layer the wave's raiders used; per-wave kills in the legacy window and common income in the minute before, the minute from the wave start and the next minute (the `raid_trace.json` windows). A time that never arose is `{"unavailable":"<reason>"}`.
- `completed_coverage` verdict, separate from the legacy proximity part: the earliest-exposed depot with a resolved ID had an engaging completed defence by `defence_by_seconds` and before its loss. Unresolved records are skipped and counted (`unresolved_records_skipped`).
- Earth and Fire scenarios: `response_worker_raid_earth.json` (from Skai) and `response_worker_raid_fire.json` (from Water), listed under the new optional `diagnostic_response_tests` of `ai_eval.json`, validated like `response_tests` but run only when named by `--only` (`AiEvalSettings.SelectedTests`). The counted suite is still exactly the existing 10 scenarios. Their headers say they are diagnostics and feed no pass count or gate.
- New files: `RaidObservation.cs`, `RaidObserverAdapter.cs`, `tests/Sim.Tests/Harness/RaidObservationTests.cs`, the two scripts, this folder (`README.md`, `analyze.py`, `exposure_table.py`, `raid_rows.csv`, `raid_summary.txt`, `exposure_table.txt`). Edited: `AiEvalSettings.cs`, `BatchOptions.cs`, `ResponseRunner.cs`, `ResponseSeeded.cs`, the harness `README.md`, `ai_eval.json`.

## Proof that nothing legacy moved

- 48 games, observation on versus off (the third seed set, three profiles, two factions): every legacy record in the `--out` file is byte-identical once the appended `raid_observation` member is removed, including `passed`, `parts`, `metric` and `final_hash` (48 of 48; `analyze.py` prints the count). The six stdout logs are identical. So the final state hash of every game is the same with the observation on.
- Earth and Fire, Standard profile, observation on versus off: 16 of 16 records identical the same way.
- Tests: `ObservationOn_ChangesNothingLegacy_AndAddsTheNewMember` (hash, RESPONSE line and legacy record prefix on a short game), `ObservationOn_KeepsThePinnedFullGameHash` (the full seed-1234 Skai raid still ends in the pinned `b400666c894e6aa2`, the pin `RaidTraceTests.RefusalObservation_ChangesNoCommand` already holds). No existing pin, bar, threshold, seed or count was edited. `ResponseGuard` reads an observed file without change (checked: a Standard-versus-control guard run on `b/` and `a/` printed `RESPONSE_GUARD HOLDS`).

## Fixtures (`RaidObservationTests`, synthetic frames, all pass)

| Fixture (test name) | What it shows |
|---|---|
| `UnfinishedTower_PassesLegacyProximity_FailsCompletedCoverage` | A foundation within 10 tiles that never completes: `ResponseChecks.Raid` part 1 passes; `completed_coverage` fails (`not_covered`); first completion, eligible target and shot are `unavailable` (`never_completed`, `no_completed_defence`), not 0. |
| `CompletedTower_WithNoPossibleShot_FailsCoverage_WithNamedUnavailableTimes` | A completed ground-only tower against air raiders: counted as completed but not engaging; eligible target `no_target_arose`, shot `no_shot_fired`; fails. Control tower that can engage and fires at tick 310: passes, shot tick 310. |
| `LostDepot_KeepsItsId_AndNeverCreditsAReplacement` | Depot 100 dies, replacement 101 appears on the spot, a tower completes after the loss: the record stays "100", one record only, tower not credited, deposit at 101 not a resumed deposit. |
| `SimultaneousRaids_GiveOneRecordPerDepot` | Two depots exposed in one wave: two records keyed by their IDs, two workers each. |
| `FeintThenSwitch_KeepsBothDepotsApartAndJudgesTheFirst` | Feint at depot 100 (no kill), switch to 101 (one kill at tick 330): two records, kills 0 and 1, verdict follows depot 100. |
| `UnresolvableDepot_IsWrittenExplicitly`, `UnresolvedRecords_AreSkippedByTheVerdict_AndCounted`, `RetaskedWorker_IsResolvedFromItsLastAssignment`, `EvacuationOrders_AreCountedAfterExposureOnly` | `ambiguous`, `no_assignment`, the history rule, the skip rule, evacuation counting. |
| `DiagnosticScenarios_AreNeverCounted`, `EarthAndFireScripts_UseTheirOwnUnitsAndTheSameRaid`, `RaidObserveFlag_NeedsResponse` | Settings and CLI. |

## Step C: the 48 games with the observation on

Per-game rows: `raid_rows.csv` (one row per (game, wave, depot) record, with the game's legacy result, coverage verdict and final hash; columns in its header). Per-profile summary: `raid_summary.txt` (`analyze.py`). "Kills by stage" names the latest milestone at or before each death (milestones relative to the first exposure of that record).

| Profile, faction | Legacy both-check pass | Completed coverage pass | Raid records | Workers exposed / killed | First reactive order after exposure (median; n; none) | Kills by stage: before any order / builder travel / construction / after completion / after evacuation order / nothing ever / tower already in place |
|---|---|---|---|---|---|---|
| s5 Skai | 1/8 | 1/8 | 37 | 187 / 106 | 18.7 s; 9; 28 | 2 / 0 / 0 / 0 / 0 / 83 / 21 |
| s5 Water | 1/8 | 1/8 | 22 | 104 / 65 | 49.8 s; 11; 11 | 20 / 0 / 0 / 0 / 3 / 41 / 1 |
| rxdd Skai | 8/8 | 5/8 | 36 | 105 / 36 | 9.7 s; 34; 2 | 11 / 3 / 1 / 1 / 9 / 0 / 11 |
| rxdd Water | 8/8 | 8/8 | 18 | 55 / 23 | 6.0 s; 16; 2 | 7 / 0 / 1 / 1 / 10 / 0 / 4 |
| rxdb Skai | 4/8 | 5/8 | 18 | 78 / 14 | 4.2 s; 16; 2 | 1 / 0 / 0 / 2 / 3 / 2 / 6 |
| rxdb Water | 7/8 | 8/8 | 13 | 37 / 12 | 9.1 s; 12; 1 | 7 / 0 / 0 / 0 / 1 / 0 / 4 |

"Reactive order" is the first build order for a defence near the depot, or the first evacuation order, issued at or after the exposure. Reactive defence chains that were built: Standard Skai 9 foundations (order to foundation median 3.9 s, foundation to completion median 15.0 s, none left unfinished), Standard Water 7 (7.0 s, 15.0 s), rxdb Skai 3, rxdb Water 7, s5 Skai 0, s5 Water 5. Evacuation order to the first deposit by an evacuated worker, median: Standard Skai 9.4 s (n=20), Standard Water 12.2 s (13), rxdb Skai 5.0 s (15), rxdb Water 6.0 s (9). Median common income, minute before / minute from the wave start / next minute (wave 0): s5 Skai 850/1022.5/985, Standard Skai 850/912.5/1027.5, rxdb Skai 850/907.5/1002.5, s5 Water 885/1055/1142.5, Standard Water 872.5/920/1070, rxdb Water 872.5/922.5/1095 (wave 1 and the other profiles' rows are in `raid_summary.txt`; wave 1's last window is cut to 30 s by the end of the 330 s run).

Legacy proximity versus completed coverage, per game (48 games): they disagree in 7. Five times the legacy part passes and coverage fails (s5 Skai 2, Standard Skai 3); twice coverage passes and the legacy part fails (rxdb Skai 1, rxdb Water 1). Reading the five: in none of them was the cause an unfinished tower (the unfinished-tower case exists only as a fixture). In the two s5 Skai games the first-threatened depot was the expansion depot 23, exposed at the spawn tick 2400, with no defence, and lost at tick 3683; the legacy part looked at the HQ (ID 1), the drop-off nearest the spawn point, which had a completed tower from tick 2150. In Standard Skai games 1, 6 and 7 the first-threatened depot was 31, exposed at tick 2575 and lost at tick 2901; the AI issued build orders for a defence near it at ticks 2570 and 2790 and no foundation was ever placed, while the HQ had a completed tower. The legacy check cannot see either case.

## Where was the time lost?

- **Control (`aggressive_s5`): before any order, and no order ever.** Of 171 workers killed over both factions (106 + 65), 124 died in records where the AI issued no evacuation and no reactive build at all, and 22 more died with a completed engaging tower already standing. Another 22 died before a later order and 3 after an evacuation order. The AI could see the raiders (seen by the AI at exposure in 59 of 59 records, first sight a median 15.7 s (Skai) and 9.6 s (Water) before the first worker was in reach), so the loss is in deciding, not in seeing.
- **Standard (`aggressive_s5_rxdd`): before the first order, and after the evacuation order.** 36 and 23 workers killed. 18 of 59 died before the first reactive order (median 9.7 s Skai, 6.0 s Water after exposure), 19 died after an evacuation order had been issued, 15 with a completed tower already in place, 3 in the builder-travel stage, 2 in construction and 2 after a reactive tower completed (7 of 59 across 16 reactive chains). The measured travel plus placement is 3.9 s (Skai) and 7.0 s (Water) and construction is a constant 15.0 s.
- **rxdb (refusal candidate):** fewest losses (14 and 12) and fastest first order (4.2 s, 9.1 s); most remaining deaths are after an evacuation order (4 of 26) or with a tower in place (10 of 26).
- **Answer.** Time is lost before an order is issued (control: 124 of 171 deaths had no order at all; Standard: 18 of 59 before the first order) and after the evacuation order (19 of 59 Standard deaths, 4 of 26 rxdb). A tower already standing did not stop deaths either (22 of 171 control, 15 of 59 Standard, 10 of 26 rxdb). Builder travel and construction are not where workers died in these 48 games: they are 5 of 59 Standard deaths, and reactive builds are rare (16 chains in 54 records).
- **The data cannot tell:** (1) why a worker died after an evacuation order (route through raider reach, order given to only part of a group, or order too late for that worker): the observation records order and death ticks but not the route geometry; the older `--raid-trace` single-run procedure has it. (2) Whether a reactive tower would have saved the workers lost during construction (the 15 s build time exceeds the raiders' kill time for a worker in reach: four Windrunners deal 30 damage per second against 40 to 50 health). (3) Order latency "before an order" mixes thinking-interval delay with decision delay; the observation sees only submitted commands. (4) Orders issued for a depot that never got a foundation (Standard Skai games 1, 6, 7) are visible as `build_order_ticks` with no foundation, but the cause (builder killed, site blocked, order refused) is not recorded. (5) Several games share the same timeline (Standard Skai games 1, 6 and 7 have identical records but different final hashes), so the 8 games are fewer independent samples than 8.

## Exposure of the four raid scenarios (diagnostic; `exposure_table.txt`)

Same raid in all four (4 Windrunners at 120 s and 4 at 240 s at tile (23, 23), prototype_1v1; Windrunner 60 health, weapon 6 damage per 0.8 s, range 4, so 4 raiders deal 30 damage per second). Worker health: Skai Fledgling 40, Water Tender 50, Earth Quarrier 50, Fire Stoker 50; so 4 raiders kill a worker in about 1.3 s (Skai) or 1.7 s (the others) once in reach. Spawn tiles: the same tile in all four scripts; the simulation accepted every spawn and raiders were seen in every game. Unit and building IDs exist in `rts/data` for each faction (`earth.titan`, `earth.quarrier`, `fire.caldera`, `fire.stoker`; test `EarthAndFireScripts_UseTheirOwnUnitsAndTheSameRaid`). The scripts differ from the Skai and Water ones only in slot 0's faction, HQ and worker.

| Faction | Profile | Games | Legacy pass | Spawn to first contact, median (range), s | Workers in the first record, median | Exposed / killed, both waves |
|---|---|---|---|---|---|---|
| skai | s5 / rxdd / rxdb | 8 each | 1 / 8 / 4 | 3.4 (0.0-4.5) / 8.8 (3.1-13.6) / 10.2 (0.0-71.7) | 5.0 / 2.5 / 2.0 | 187/106, 105/36, 78/14 |
| water | s5 / rxdd / rxdb | 8 each | 1 / 8 / 7 | 5.9 (0.0-9.6) / 0.0 (0.0-16.4) / 0.0 (0.0-75.8) | 7.5 / 5.0 / 3.0 | 104/65, 55/23, 37/12 |
| earth | s5 / rxdd / rxdb | 8 each | 0 / 8 / 5 | 0.0 (0.0-8.8) / 12.9 (0.0-17.1) / 40.0 (0.0-79.9) | 8.0 / 5.0 / 2.0 | 190/109, 59/28, 64/6 |
| fire | s5 / rxdd / rxdb | 8 each | 0 / 8 / 3 | 0.0 (0.0-0.1) / 2.2 (0.0-6.2) / 0.0 (0.0-0.0) | 7.0 / 4.5 / 5.5 | 191/113, 56/29, 112/45 |

Exposure is comparable in kind (same raiders, same spawn, contact within seconds in most games, four to eight workers present) and the control profile loses 57 to 63 percent of the exposed workers in all four. The Earth and Fire pass counts, 0/8, 8/8 and 5/8 or 3/8, are not comparable with the counted Skai and Water suite and must not be used for any gate. A first contact of 0.0 s means a worker was already in reach at the spawn tick (2400), as in the Skai and Water scenarios.

## Failed or surprising cases

- Two earlier builds of the observation were discarded and the 48 games re-run: the first lacked kill ticks and "seen by the AI at exposure", the second resolved no depot for workers the AI had already evacuated (most Standard exposures: no field when the raiders arrive), which made the verdict unavailable in 13 of 48 games. Resolving a re-tasked worker from where it last had a field assignment fixed that; `assignment_from_history` counts those workers (64 of 105 Standard Skai exposures). Only the second build's outputs were kept (`old/`, not used); the first build's were deleted.
- A cleanup `pkill -9 -f BalanceHarness` I ran while restarting a run also hit the other builder's harness processes (path `scratchpad/p13/H`, started 23:30). Their coordinator relaunched workers, but at least one of their runs may have recorded a worker failure around 23:30 UTC. This was my mistake; later kills used process IDs of my own worktree only.
- Standard Skai: 3 of 8 games have a legacy pass and a failed coverage verdict (see above); this means the legacy 8/8 overstates defence of the first-threatened depot.

## Tests

Run (Release, 4 cores shared): `FullyQualifiedName~RaidObservationTests` (14 passed); then `dotnet test rts/tests/Sim.Tests -c Release --no-build --filter "FullyQualifiedName~Harness|FullyQualifiedName~SkirmishAiTests|FullyQualifiedName~AiDifficultyTests"`: 212 passed, 0 failed, 0 skipped (35 min 58 s). That covers every class in the `Rts.Sim.Tests.Harness` namespace (including `ResponseGuardTests`, `LadderTests`, `ResponseTests`, `RaidTraceTests`, `HarnessBatchTests`) and the filtered AI classes. `dotnet build rts/RtsGame.sln -c Release` was clean (0 warnings, 0 errors).

Not run: the rest of the suite (about 1 h 40 min), including Sim determinism, replay, network, Unity-side and the long ladder or batch tests outside the `Harness` filter.

## Rollback

Leave `--raid-observe` off (it is off by default): every output is then byte-identical to `c8905bb`. To remove it completely revert the commit on `review/cpu-pr1-observe` (`git revert <tip>`); it touches only the harness, one test file, `ai_eval.json`, two diagnostic scripts and this folder. The optional `diagnostic_response_tests` key in `ai_eval.json` is removed by the same revert (an older reader would reject the unknown key).
