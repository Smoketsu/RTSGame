<!-- rts/tools/BalanceHarness/README.md: what the headless runner does today and what the balance harness grows into. -->
# Balance harness (headless runner)

A console program that plays the simulation without Unity. It is the proof that the simulation is engine-free and
deterministic, and it is the seed of the balance harness described in the Game Design Proposal ("Matchups and
balance / Balance philosophy").

## What it does now (Phase 0)

1. Reads every `*.json` file under `--data` (normally `rts/data`) and hands the text to `Rts.Sim.Data.DataLoader`.
   This tool does the file IO; the simulation assembly never does.
2. Parses the command script with `Rts.Sim.Data.CommandScript` (in the simulation assembly, so the Unity host reads the very same file) and builds a `Simulation` from the loaded content, `BuiltInMechanics.CreateRegistry()` and the players in the script.
3. Submits the script's commands, steps the requested number of ticks, and prints:
   - one line per state hash: `tick=<n> hash=<16 hex digits>` (every `state_hash_interval_ticks`, default 20 = once a second);
   - a final line `STATE_HASH=<16 hex digits>` for the state after the last tick.
4. Exit code 0 on success. Any error (bad arguments, missing file, invalid data, bad script) prints
   `error: <message>` to stderr, where data and script errors start with the file path and name the field, and exits with 1.
   Commands the simulation rejects (for example moving a unit that does not exist) print a `warning:` on stderr and do not change the exit code.

5. Skirmish AI (Phase 1, `rts/src/Ai`): a player entry with `"ai": "<profile>"` in the script, or the repeatable option
   `--ai <slot>:<profile>`, attaches a `SkirmishAiController` playing that slot by `rts/data/ai/<profile>.json` (an option
   wins over the script for the same slot). Before every step the controllers think in ascending slot order and submit
   ordinary commands for that tick. In a match with two or more teams the run stops as soon as `MatchOutcome` is decided.
   Every run prints `OUTCOME winner=<team number> tick=<n>` (or `OUTCOME winner=draw tick=<n>`, or `OUTCOME undecided tick=<n>`
   when the tick limit is reached first; n is the last tick stepped) just before `STATE_HASH`.
   `rts/data/scripts/ai_vs_ai.json` is the Phase 1 exit script: Skai (aggressive AI) against Water (defensive AI) on `greybox_1v1`.

Same data, script, seed and tick count always give the same output, on any machine. CI runs the smoke script twice and
requires the two `STATE_HASH` lines to match. The default script, `rts/data/scripts/smoke.json`, is also what the Unity
`SimulationHost` plays, so the `tick=<n> hash=<hex>` lines can be compared with the Unity Console (see `docs/UNITY_SETUP.md`).

```
dotnet run --project rts/tools/BalanceHarness -- --data rts/data [--script <file>] [--ticks N] [--seed S] [--record <replay file>] [--ai <slot>:<profile> ...]
dotnet run --project rts/tools/BalanceHarness -- --data rts/data --script rts/data/scripts/ai_vs_ai.json --ai 0:aggressive --ai 1:defensive
```

| Option | Meaning | Unit and range |
| --- | --- | --- |
| `--data <folder>` | Data folder with `tuning/`, `units/`, `factions/`, `maps/`, `cycles/`, `ai/`, `scripts/` | Required |
| `--script <file>` | Script JSON (comments allowed) | Optional; default `<data folder>/scripts/smoke.json` |
| `--ticks N` | Overrides the script's `ticks` | Ticks, 0 to 1 000 000 |
| `--seed S` | Overrides the script's `seed` | Unsigned integer |
| `--ai <slot>:<profile>` | Repeatable: an AI plays player slot `<slot>` with `rts/data/ai/<profile>.json` | Slot 0 to 254 (must be a script player); profile file name without `.json` |
| `--record <file>` | Writes a replay of the run (script and AI commands, hash checkpoints, final hash; ADR-009) after the `STATE_HASH` line and prints `REPLAY_RECORDED file=<path> ticks=<n> commands=<n> checkpoints=<n>`; `tools/ReplayCheck` verifies it | Any writable file path |

## Script format

Scripts live in `rts/data/scripts/` (the data loader skips that folder; `Rts.Sim.Data.CommandScript` parses them). See `rts/data/scripts/smoke.json`, which is commented line by line. In short:

```
{ "$schema_version": 1, "$doc": "...", "seed": 1234, "ticks": 600,
  "players":  [ { "id": 0, "team": 0, "faction": "skai", "name": "A" }, ... ],
  "commands": [ { "tick": 0, "issuer": 0, "sequence": 0, "type": "spawn_unit",
                  "definition": "skai.windrunner", "owner": 0, "x": "4", "y": "4" },
                { "tick": 20, "issuer": 0, "sequence": 1, "type": "move_unit", "unit": 1, "x": "20.5", "y": "12" },
                { "tick": 300, "issuer": 0, "sequence": 2, "type": "remove_unit", "unit": 1 },
                { "tick": 310, "issuer": 255, "sequence": 0, "type": "noop" } ] }
```

- `issuer` 255 means "the script itself" (no player). `x` and `y` are tiles, written as decimal text or as numbers.
- Command `type` values: `noop`, `spawn_unit` (`definition`, `owner`, `x`, `y`; script issuer only), `move_unit` (`unit`, `x`, `y`), `remove_unit` (`unit`), `attack_move` (`unit`, `x`, `y`), `attack_unit` (`unit`, `target`), `stop` (`unit`), `root_hq` and `uproot_hq` (`unit`), `gather` (`unit`, `field`: index in the map's `resource_fields`), `train_unit` (`producer`, `definition`) and `build_structure` (`unit`: the worker, `definition`, `x` and `y` as whole tile numbers; the worker walks to the site and places the structure after `worker_placement_seconds`; the site must be explored). `pick_cycle` (`cycle`: a cycle ID) forces the next Planetary Cycle when issued by the script (issuer 255); a player on the Core-holding team may issue it too. The harness passes the data set's cycles to the match. `cast_wave` (`unit`: the caster, `x`, `y`: the point the wave heads towards) casts the Water wave; `rts/data/scripts/flood_smoke.json` exercises flood sources and the flood limits. `rts/data/scripts/economy_smoke.json` exercises the HQ and economy commands on `greybox_1v1`.
- Entity IDs start at 1 and are handed out in the order spawn commands are applied: by tick, then issuer, then sequence.
- Commands scheduled at or after the last tick never run; the tool warns about them on stderr.
- Unknown keys, missing keys and wrong types are errors that name the script path and the field.

## What it grows into (Phase 2)

The same executable becomes the AI-versus-AI balance harness. Planned shape, with the numbers coming from
`rts/data/tuning/harness.json` and `hq.json` rather than from code:

- Play **500 games per matchup per map** (`games_per_matchup_per_map`) with scripted or AI players, in parallel, each game
  headless and seeded, so a whole run finishes on one developer machine.
- Report per matchup and map: **win rate** (flag matchups outside the target band), **match length** (median, with the
  hard cap `water_vs_earth_median_max_seconds` for water versus earth), and **HQ time to kill** against the
  strongest HQ-killing army (the survivability floor `hq_floor_seconds` at `hq_floor_supply`).
- Write results as a machine-readable file (JSON or CSV) plus a short text summary, so CI can fail a build whose balance drifts.
- Keep the determinism check: every game still ends with a `STATE_HASH`, and replaying a seed must reproduce it.

## Batch mode (Phase 2 step 5)

`--batch` plays N AI-versus-AI games per matchup per map in parallel worker processes (this same executable with `--worker`) and writes
`report.md`, `results.jsonl` and `hq_floor.jsonl` to `--out` (default `rts/build/harness`). Spec: `rts/docs/specs/balance_harness.md`; settings:
`rts/data/tuning/harness_batch.json`.

```
dotnet run --project rts/tools/BalanceHarness -c Release -- --data rts/data --batch [--ci | --games N] [--jobs J] [--maps a,b] [--matchups x_vs_y,...]
    [--seed S] [--max-game-seconds T] [--verify K] [--out <dir>] [--report-only]
```

Exit codes: 0 every hard limit passed or deferred (or `--report-only`), 1 error, 2 a hard limit failed, 3 the determinism spot check failed.
The report never depends on `--jobs`. The single-run mode above is unchanged.

## Trace mode

`--trace` plays the one AI-versus-AI game a batch would play for a map, matchup, base seed and game index (same seed derivation, AI profile and cap),
and writes a readable timeline: every 30 game-seconds one line per player (bank, income, supply, workers (`gather=` counts every worker in a gather loop; `waiting=` is how many of those queue at a full field, specs/field_saturation.md), structures, army, trained and lost,
HQ, commands by kind, rejected commands by reason, attack state, army distance to the enemy HQ), then a summary with totals, first ticks, stance
changes and each player's last 20 commands. Build orders are reported as ordered (spend on acceptance), placed (the structure appeared) and cancelled by reason (`new_order`, `worker_lost`, `site_blocked`, `site_occupied`, `unreachable`; refunds come off the spent total). It only reads events and state, so the final state hash equals the untraced game's.

```
dotnet run --project rts/tools/BalanceHarness -c Release -- --data rts/data --trace --map greybox_1v1 --matchup skai_vs_water --seed 20261026
    [--game N] [--max-game-seconds T] [--out <file>]
```

With `--profile-a <id> --profile-b <id>` the two slots play the ladder seat rule for the game index (use the ladder's `--seed` and `--max-game-seconds` to replay a ladder game). Without `--out` the timeline goes to stdout; the game's batch-style result line is always printed to stdout after it. A review made with it is in
`rts/docs/reports/ai_trace_2026-11-16/`.

A player whose profile has `use_threat_map` true (`aggressive_s5_s`) gets a `thr=s<sightings>/e<Enemy at own HQ cell>/o<Own at own HQ cell>/m<largest Enemy>@<column>,<row>` column on each sample line (ai_threat_map.md 3.5); other profiles' lines are unchanged. `--threat-grid` additionally prints, at each sample for such a player, `threat enemy P<n>` and one line per grid row, then `threat own P<n>` the same way.

## Fight mode (micro benchmark, packages F1 to F3)

Spec: `rts/docs/specs/micro_benchmark.md`. Settings: `rts/data/scripts/fights/fights.json` (read by `FightSettings`; one value per line, so a script can edit it by key) and the matchups file
`rts/data/scripts/fights/matchups.json` (read by `FightMatchups`). Both live under `scripts/`, outside the content digest. `--fights` plays equal-value army fights with no strategic AI
and no HQ: every swept combat unit and composition against every other, in both seats, on every terrain case (`flat`, `high_ground`, `flooded`, `choke`) at every army value. The control is
plain attack-move with idle re-targeting. A fight ends by elimination, a stalemate (neither side can target the other, or no damage for a while) or the cap. The winner is the side with
value left, and the output is a value-exchange matrix.

```
dotnet run --project rts/tools/BalanceHarness -c Release -- --data rts/data --fights [--jobs J] [--seed S] [--only <fight id>] [--out <dir>] [--strict]
```

- Fights run in worker processes (`--worker --fights --first <i> --count <n>`), the HQ floor trials as `--worker --fights --hq-floor <attacker faction>:<unit or composition>:<defender faction>:<rooted|uprooted>`.
  The first `verify_fights` fights are re-run in-process and must give identical JSON lines. No output depends on `--jobs`; elapsed time goes to stderr only.
- `--only <fight id>` (for example `flat/1500/water.grasper/water.ink_lobber`) plays one fight in-process and prints its JSON line; no files, no checks.
- Writes `fights.jsonl`, `hq_floor.jsonl` and `fights.md` to `--out` (default `rts/build/harness/fights`). stdout: `fights <done>/<total>` progress, one `CHECK <name> PASS|FAIL <detail>` per design-rule check, then
  `FIGHTS fights=<n> decided=<n> draws=<n> stalemates=<n> unresolved=<n> mismatched=<n> checks_passed=<n> of=<m> dome_absorbed=<n>`. A stalemate with reason `dome_absorbed` had dome-absorbed shots inside the idle window (skirmish_ai_v4.md S.4); `no_damage` had none.
- Exit codes: 0 done (failed checks included), 1 error, 2 a check failed and `--strict` was given, 3 spot check mismatch.
- The checks (`FightChecks`) are the P-005 section 1.6 rules 1 to 6 plus `matchups_agree`; the HQ floor (rule 6) reuses `HqFloorTrial`, extended to compositions.
- A new unit joins the sweep by being a combat unit (mobile, supplied, armed, not a worker or HQ); `matchups_agree` then fails until it has an entry in `matchups.json`.

## Ladder mode and response mode (skirmish AI v3, package A)

Spec: `rts/docs/specs/skirmish_ai_v3.md` A.1, A.2 and A.4. Settings: `rts/data/scripts/ai_eval/ai_eval.json` (read by `AiEvalSettings`; unknown keys and bad values are errors naming the file and the field).

```
dotnet run --project rts/tools/BalanceHarness -c Release -- --data rts/data --ladder --profile-a <baseline id> --profile-b <candidate id>
    [--games N] [--maps a,b] [--matchups x,y] [--jobs J] [--seed S] [--max-game-seconds T] [--out <dir>] [--non-regression]
dotnet run --project rts/tools/BalanceHarness -c Release -- --data rts/data --response --profile <id> [--only <script file name>]
```

- `--ladder` plays profile A (baseline) against profile B (candidate) on every selected map and matchup, in both seats (game g: slot s plays A when `(g / 2) % 2 == s`, else B; factions swap on odd g), in the same worker processes as `--batch`.
  It writes `ladder.jsonl` and `ladder.md` to `--out` (default `rts/build/harness/ladder`) and prints `LADDER candidate=<id> baseline=<id> decided=<n> wins=<n> fraction=<0.000> distinct=<n> mirror=<wins>/<decided> cross=<wins>/<decided> bar=<0.000> PASS|FAIL`.
  Every game record carries `play_signature` (hash of every AI command, independent of the seed); `ladder.md` counts distinct games, puts Wilson intervals over them, splits mirror and cross-faction rows, and warns (never gates) when a cell's distinct share is below `ladder_min_distinct_fraction` in `ai_eval.json` (skirmish_ai_v4.md S).
  Every game record also carries `opening0` and `opening1` (the opening each slot's AI drew, "" for a profile without openings; skirmish_ai_v4_rl.md H.1); when any record has one, `ladder.md` gets a `## Openings` section (draws, use share, mirror games against other openings, wins, distinct games, Wilson interval, cross games) and `WARNING opening ...` lines for an opening drawn too often or winning too many or too few mirror games (thresholds `opening_*` in `ai_eval.json`); with `--non-regression` a `WARNING mirror: ...` line appears when the mirror row's Wilson upper bound over distinct games is below `ladder_mirror_upper_min`. None of them changes the exit code.
  Draws count as decided games and not as wins. Exit codes: 0 pass, 1 error, 2 bar missed or too few decided games, 3 determinism spot check failed (`ladder_verify_games` games re-run in-process).
  Every record line carries `profile_slot0` and `profile_slot1`.
- `--response` plays each scenario of `ai_eval.json` `response_tests` (a script in `rts/data/scripts/ai_eval` whose slot 1 is a responder profile `rt_*`, slot 0 the profile under test) with a read-only observer and prints
  `RESPONSE <script> <check> PASS|FAIL p<n>=PASS|FAIL <metric>=<value> ...` per scenario and `RESPONSE_SUMMARY passed=<n> of=<m>`; exit 0 all passed, 1 error, 2 any failed.
  Part 1 of `air_answer` reads the enemy model of the AI under test (`AiMemory.ModelAirKnownTick`, skirmish AI v3 package B); a profile with `use_enemy_model` false (such as `aggressive`) has no model, so it always fails there (`model_air_known_s=none`).

### Seeded response runs and the response guard (specs/response_suite_guard.md, RG-1 and RG-2)

```
dotnet run --project rts/tools/BalanceHarness -c Release -- --data rts/data --response --profile <id> --seeds N [--seed B] [--jobs J] [--out <file>] [--only <script file name>]
dotnet run --project rts/tools/BalanceHarness -c Release -- --data rts/data --response-guard --from-a <baseline.jsonl> --from-b <candidate.jsonl>
```

- **`--seeds N`** (1 to 64; without it `--response` is unchanged) plays every selected scenario N times. Game g gets match seed `SeedDerivation.GameSeed(B, map ID, script file name without .json, g)`; `--seed B` is the base seed (default `response_guard_base_seed` of `ai_eval.json`). One worker process per (scenario, g) runs through `WorkerPool` (`--jobs J` at once, default the processor count; `RTS_WORKER_CACHE` resumes). Stdout is in (`response_tests` order, g) order: the `RESPONSE ...` line with ` seed=<g>` appended, then per scenario `RESPONSE_RATE <script> passed=<k> of=<N>`, then `RESPONSE_SUMMARY passed=<k> of=<games>`. Exit 0 all passed, 1 error, 2 any failed.
- **`--out <file>`** (with `--seeds`) writes JSON Lines, one record per game: `script`, `check`, `game`, `seed` (decimal string), `profile`, `content_digest` (x16), `passed`, `parts` (`number`, `passed`, `metric`), `final_hash` (x16). The file does not depend on `--jobs`.
- **`--response-guard`** joins two such files on (`script`, `game`) and prints per scenario `RESPONSE_GUARD_SCENARIO <script> baseline_passed=<k> candidate_passed=<k> of=<N> B=<b> C=<c> p_pt=<p>` (B: baseline passed and candidate failed; C: the reverse; `p_pt` the exact one-sided sign-test p-value in parts per 10 000, ` RG-a` appended when it is at or below `response_guard_scenario_alpha`), then `RESPONSE_GUARD_SUITE B=<sum> C=<sum> p_pt=<p>` (` RG-b` when at or below `response_guard_suite_alpha`), then `RESPONSE_GUARD HOLDS` (exit 0) or `RESPONSE_GUARD FAILS <RG-a:<script> ... RG-b>` (exit 2). Files that differ in scripts, games or seeds exit 1 with a message naming the record. The four `response_guard_*` keys are in `ai_eval.json`.

### Raid observation (`--raid-observe`, opt-in)

```
dotnet run --project rts/tools/BalanceHarness -c Release -- --data rts/data --response --profile <id> --only response_worker_raid_skai.json --raid-observe
dotnet run --project rts/tools/BalanceHarness -c Release -- --data rts/data --response --profile <id> --seeds N [--seed B] --only <raid script> --raid-observe --out <file>
```

- Plan: `rts/docs/reports/skirmish_cpu/CLAUDE_IMPLEMENTATION_PLAN.md` section 1; results: `rts/docs/reports/skirmish_cpu/raid_observation/README.md`. Code: `RaidObservation.cs` (the observer, pure) and `RaidObserverAdapter.cs` (reads the simulation, wraps the AI's controller so its commands are shown to the observer and forwarded unchanged).
- **Off by default.** With the switch off nothing the harness prints or writes changes. With it on the RESPONSE lines, `parts`, `passed` and `final_hash` are identical (the observation only reads events and state after each step, the commands the AI submits and the AI team's own vision) and a `raid_observation` member is appended after `final_hash` in each `--out` record; without `--seeds` a `RAID_OBSERVATION <json>` line follows the RESPONSE line. It applies to `raid` scenarios only; other scenarios in the same run are unchanged.
- It records, per wave and per **original threatened depot** (the entity ID of the complete own drop-off nearest to a threatened worker that has a field assignment, resolved at the first exposure and kept after the depot dies; `ambiguous` when two are equally near, `no_assignment` when the worker has no field or no drop-off stands; a replacement depot is never credited): first sight of the raiders by the AI's team, first exposure, first build order, first foundation, first completion, first eligible target and first shot of a completed defence, first evacuation order, first resumed deposit and the longest deposit gap, workers exposed, killed, building, idle and evacuated, the completed defences covering the depot (within `defence_radius_tiles`) at three times, and the per-wave kills in the legacy window and common income before, in and after the wave (the windows of `raid_trace.json`). A time that never arose is `{"unavailable":"<reason>"}`, never 0 seconds.
- `completed_coverage` is a separate verdict next to the legacy proximity part (which is unchanged): the first-threatened depot has a completed defence that can target the raiders' layer by `defence_by_seconds`.
- `diagnostic_response_tests` in `ai_eval.json` lists scenarios (the Earth and Fire worker raids) that are validated like `response_tests` but never counted: they run only when named by `--only`, and the counted suite stays at ten scenarios.

## Paired ladder, stated power and the fight predictor (specs/balance_measurement.md, M.1, M.2, C)

```
dotnet run --project rts/tools/BalanceHarness -c Release -- --data rts/data --ladder --paired --profile-a <baseline id> --profile-b <candidate id> [--games N] [--maps a,b] [--matchups x,y] [--jobs J] [--seed S] [--max-game-seconds T] [--out <dir>]
dotnet run --project rts/tools/BalanceHarness -c Release -- --data rts/data --predict-fights [--from <fights.jsonl>] [--profile <id>] [--predict-kite-factor <0 to 1>] [--jobs J] [--seed S] [--out <dir>]
```

- **`--paired`** (with `--ladder`, a ladder worker or `--trace --profile-a --profile-b`; an error with `--non-regression`) changes the seat layout: game g of a cell is in pair `p = g / 2`, the candidate (profile B) plays slot `g % 2`, the factions swap on odd pairs and both games of a pair share `SeedDerivation.GameSeed(base, map, matchup, p)`. `--games` stays a multiple of 4.
  A paired record ends with `"pair":<p>,"candidate_slot":<0|1>`; unpaired records have no such keys. Everything that needs the candidate's slot reads it from the record (`LadderTally.CandidateSlot(GameRecord)`), and workers, the spot check and `--trace` all play through `GameRunner.PlayLadder`.
- **What a pair means.** Candidate won both games = W, baseline won both = L, one win each (the same slot won both) = S "concordant", any draw or undecided game = incomplete (left out and counted). Equal pair signatures (FNV-1a over the two play signatures) count once. The exact two-sided sign test, the Clopper-Pearson interval on W / (W + L) (grid of 1/1000), the advantage and the minimum detectable effect are integer arithmetic (`PairedStats`, `BigInteger`), so reports are the same on every machine. Settings `effect_alpha`, `effect_z_alpha`, `effect_z_power` and `paired_min_complete_fraction` are in `scripts/ai_eval/ai_eval.json`.
- **Pairing kind** per faction, printed in the report and on the last line: `full` when both profiles have the same openings, the same units in every composition and equal jitter settings (then each slot draws the same opening, band steps and expansion offset in both games), `seed` otherwise (only the random streams are shared).
- `ladder.md` gains a `## Pairs` table (per cell, then `mirror`, `cross`, `all`: pairs, complete, distinct complete n, S, W, L, plain counts, discordant share r, openings held, p, advantage with interval, MDE). The verdict uses the `all` row.
- Last stdout line: `PAIRED candidate=<id> baseline=<id> pairs=<n> complete=<n> distinct=<n> concordant=<S> candidate_both=<W> baseline_both=<L> p=<0.0000> advantage=<+x.x> interval=[<+x.x>,<+x.x>] mde=<x.x> pairing=<faction>:<full|seed>,... verdict=<PASS|FAIL|NO_MEASURABLE_EFFECT|INCOMPLETE>`. Exit codes: 0 PASS, 2 FAIL or INCOMPLETE (complete pairs below `paired_min_complete_fraction`), 3 spot check failed, 4 NO_MEASURABLE_EFFECT (not significant: effects below the printed MDE could not have been seen), 1 error.
- An unpaired `--ladder` prints one information-only line just before the `LADDER` line (and repeats it in `ladder.md`); the exit code stays bar-based: `EFFECT candidate=<id> baseline=<id> games=<n> wins=<w> p=<0.0000> advantage=<+x.x> interval=[<+x.x>,<+x.x>] mde=<x.x> verdict=<PASS|FAIL|NO_MEASURABLE_EFFECT>` (n = distinct games with a winner). Records, `ladder.jsonl` and the `LADDER` line are unchanged.
- **`--predict-fights`** scores `FightPredictor` against measured fights (spec C): with `--from <fights.jsonl>` it reads the records, without it it runs the `--fights` sweep exactly as `--fights` does (same files) and then evaluates. It predicts each fight from its two armies, counts decided fights for the headline accuracy (stalemates, unresolved fights and draws are scored apart: they agree when the predictor says "none"), and writes `predict.jsonl` and `predict.md` (accuracy by unit pair, side, terrain case, army value and unmodelled mechanic, the calibration table of the predicted margin, the no-winner table, and the decision of the proposed rule: SIMULATE, FIX_FORMULA or DEVELOPER_CHOICE with the thresholds beside the measured values) to `--out` (default `rts/build/harness/fights`). Settings: `scripts/fights/predict.json` (outside the content digest). Last line: `PREDICT fights=<n> judged=<n> decided=<n> correct=<n> accuracy=<0.000> clean=<correct>/<decided> no_winner_agree=<a>/<b> decision=<...> (proposed thresholds)`. Exit 0 (any decision), 3 spot check of a sweep, 1 error. A report is in `rts/docs/reports/predict_fights/`. **`--predict-kite-factor <f>`** (only with `--predict-fights`; `f` a decimal from 0 to 1, else an error naming the flag) predicts every record with the kite term of `rts/docs/specs/ai_kite_correction.md` (`PredictorSettings.WithKite(f, kite_min_range_gap_tiles, kite_speed_ratio_min)` of the profile; both seats corrected). Each `predict.jsonl` line then ends with `"kite_pair":true|false` (some unit of one seat is kited by a unit of the other and can hit it), `predict.md` gains a table of accuracy on decided fights split by `kite_pair`, and the PREDICT line ends with ` kite_factor=<f> kite_pair_fights=<n>`. Without the flag every output byte is unchanged.

## Opponent pool, behaviour checks and the balance report (specs/balance_measurement.md, M.3 to M.5)

```
dotnet run --project rts/tools/BalanceHarness -c Release -- --data rts/data --pool --profile-b <candidate> [--stage 1|2|all] [--pairs N] [--matchups x,y] [--maps a,b] [--jobs J] [--seed S] [--max-game-seconds T] [--out <dir>]
dotnet run --project rts/tools/BalanceHarness -c Release -- --data rts/data --behaviour --profile-a <baseline> --profile-b <candidate> [--checks id,id] [--paired-faction <faction id>] [--candidate-faction <faction id>] [--wave-observe] [--games N] [--maps a,b] [--matchups x,y] [--jobs J] [--seed S] [--max-game-seconds T] [--out <dir>]
dotnet run --project rts/tools/BalanceHarness -c Release -- --data rts/data --balance [--profile <id>] [--games N] [--maps a,b] [--matchups x,y] [--jobs J] [--seed S] [--max-game-seconds T] [--out <dir>] [--from <balance.jsonl>] [--fights-from <fights.jsonl>] [--strict]
```

- **`--pool`** plays the candidate (`--profile-b`) as a paired ladder (see above) against every member of `scripts/ai_eval/pool.json` of the chosen stage (default 1), all chunks of all members in one worker pool. A member is a profile, optionally with one forced opening per faction (`AiProfile.WithForcedOpenings`, the only change under `rts/src/Ai`: a copy whose plan has that one opening at weight 1; no AI file and no play changes). A member that is the candidate's own profile without forced openings is skipped. Workers get `--pool-member <id>`; records carry `"member":"<id>"` and name the baseline side by the member ID. Pairs per cell come from `stage1_pairs_per_cell` / `stage2_pairs_per_cell` (`--pairs` overrides, even); the pool plays mirror cells only (`pool_matchups`) while the cross cell is decided by faction. The gate (`PoolGate`) classifies each member from its `all` row: **worse** (significant at `effect_alpha`, W below L), else **incomplete** (complete pairs below `paired_min_complete_fraction`), else **better** (W above L, significant at `effect_alpha` divided by the members run when `better_bonferroni` is on), else **no_effect**; the pool verdict is FAIL if any member is worse, else INCOMPLETE, else PASS if any is better, else NO_MEASURABLE_EFFECT. Writes `pool.jsonl` and `pool.md` (default `rts/build/harness/pool`); stdout has one `MEMBER <id> complete=...` line per member (the PAIRED line fields) and the last line `POOL candidate=<id> stage=<s> members=<run> skipped=<n> better=<n> worse=<n> no_effect=<n> incomplete=<n> games=<records written> verdict=...`. Exit codes as the paired ladder (0 PASS, 2 FAIL or INCOMPLETE, 3 spot check, 4 NO_MEASURABLE_EFFECT).
- **Game summary.** `--behaviour` and `--balance` games run a read-only `SummaryObserver` (spending through the shared `PlayerLedger`, bank at `summary_bank_times_seconds`, income per `summary_bucket_seconds` bucket, HQ moves, units trained, structures completed, mechanic uses from `MechanicDetectors`, own workers at each bank time (`workers`, null after the game ended) and the completion tick of each non-HQ drop-off (`drop_off_ticks`); older records without the last two parse as empty); the record gets `"summary0"` and `"summary1"`. The observer never submits or steps, so the state hash and play signature are those of the unobserved game.
- **Production and defence metrics** (spec `rts/docs/specs/ai_production_defence.md` section 7). With the settings of `ai_eval.json` (`summary_window_seconds`, `summary_sample_seconds`, `fed_window_seconds`, `raid_radius_tiles`, `bank_mean_from_seconds`) the summary observer also runs `ProductionMetricsCollector` and appends `worker_losses`, `worker_fed_losses`, `raid_seconds`, `raid_unanswered_edge_seconds`, `producers`, `capacity`, `income_60`, `army_supply` (sample arrays, null after the game ends) and `bank_mean` to each slot summary, then (revision 2, reported only) `overrun_second`, `worker_losses_pre_overrun` and `worker_fed_losses_pre_overrun` (setting `overrun_supply`; the first second at which enemy army supply near the slot's base reached it, and the losses before it); `balance.md` gets a "Production and defence metrics" section with per-cell medians. Measurement only: it reads everything the harness sees and never reaches a controller. An observer built without settings writes none of these keys.
- **`--behaviour`** plays the paired layout with the summary observer (`games_per_cell` of `scripts/ai_eval/behaviour_checks.json`), evaluates every enabled check (`--checks` narrows) for both profiles and prints `BEHAVIOUR <check> profile=<id> games=<slot-games> held=<n> violated=<n> unjudged=<n> metric_median=<0.000> metric_max=<0.000> bar=<0.000> PASS|FAIL [extra]` per check and profile (candidate first), then `BEHAVIOUR_SUMMARY candidate=<id> passed=<n> of=<m>`. Checks are registered by ID in `BehaviourChecks.cs` and declared in the data file (`static_defence_share`, `hq_move_new_income`, `workers_at` (own workers at one bank time) and `first_drop_off` (second of the first non-HQ drop-off), specs/ai_budget_queues.md B.4.1; `income_by` (common plus rare_weight x rare deposited by `at_seconds`, specs/ai_economy_calc.md 3.1, with `print_by_opening` it adds `BEHAVIOUR_BY_OPENING check=<id> profile=<id> faction=<f> opening=<o> games=<n> metric_median=<m>` lines; summaries also carry `workers_by_bucket` and `spent_other_by_bucket`); `econ_gap` (specs/ai_economy_calc.md 3.2, `EconomyModel.cs`: the decision gap in permille between the best worker and depot schedule found by grid search in an integer economy model and the AI's own schedule replayed in it, extras `total_gap_sum`, `model_error_sum`, `gap_judged`)); an entry with an unknown ID is an error, a registered check without an entry is listed as "not declared" in `behaviour.md` and not run. Exit 0 every candidate check passes, 2 any fails, 3 spot check. Writes `behaviour.jsonl` and `behaviour.md`.
- **Threat-map metrics and the paired behaviour test** (spec `rts/docs/specs/ai_threat_map.md` section 7, package S-M). Every summary also carries `drop_off_life` (one `[placed_tick, death_tick]` per own non-HQ drop-off structure, -1 while alive; `death_tick` is an enemy kill) and `harass` (`[squads, worker_kills, kills_value, losses_value]` of the controller's harass squad up to the summary window), collected by `ThreatMetricsCollector`; records without them parse as empty and zero. Three new checks use them: `depot_losses_young` (drop-offs killed within `young_seconds` of placement, before the slot's `overrun_second`), `harass_trade` (value killed less value lost) and `harass_squads`; each always holds, so the bar is the paired test. A check entry in `behaviour_checks.json` with `paired_direction` (`lower` or `higher`) adds one `BEHAVIOUR_PAIRED check=<id> candidate=<b> baseline=<a> pairs=<n> unjudged_pairs=<u> better=<W> worse=<L> ties=<T> p=<0.0000> mde_permille=<m> verdict=<BETTER|WORSE|NO_MEASURABLE_EFFECT>` line after the check's lines and a row in the `## Paired` table of `behaviour.md`: per pair of the paired layout the candidate's metric is summed over its two slots (the baseline's likewise), the exact two-sided sign test runs at `effect_alpha`, and `mde_permille` is the share of decisive pairs in which the candidate must be better to be seen with power 0.80 (`PairedStats.MdeSharePermille`). `pairs` counts the judged pairs; a pair with an Unjudged slot-game is left out and counted in `unjudged_pairs`. A run with no `paired_direction` prints nothing new.
- **Faction-paired test and four checks** (spec `rts/docs/specs/ai_reef_runner_defence.md` section 4, package RR-M). `--paired-faction <faction id>` (only with `--behaviour`; an unknown faction is an error naming the flag) makes the paired test use, in each pair, only the slot-games whose slot plays that faction: X is the candidate's metric over its slot-games of that faction, Y the baseline's likewise (a cross pair gives the candidate's and baseline's Water slots, a mirror pair of the faction both slots). A pair in which the candidate or the baseline has no slot-game of the faction is skipped and counted in `skipped_pairs`, never in `unjudged_pairs`. With the flag each `BEHAVIOUR_PAIRED` line ends with ` faction=<id> skipped_pairs=<n>` and the `## Paired` table gains the same two columns; without it every output byte is unchanged, and the per-profile `BEHAVIOUR` lines never change. Four checks, always Held (the bar is the paired test): `won` (1 / 1 when the result names the slot), `worker_losses_pre_overrun` (`Production.WorkerLossesPreOverrun`; Unjudged without production metrics), `army_supply_ratio_at` (own `ArmySupply` over the enemy's, at least 1, at `at_seconds`, one of `summary_sample_seconds`; Unjudged when either sample is null) and `trained_unit` (`Trained[unit]`, `unit` a unit of the data set).
- **Candidate-only seat and wave observer** (spec `rts/docs/specs/ai_water_wave.md` section 3, CPU part of work item 4). `--candidate-faction <faction id>` (only with `--behaviour`, and only together with `--paired-faction` naming the same faction; anything else, and an unknown faction, is an error naming the flag) gives the candidate profile (`--profile-b`) only to the seat that plays that faction: `GameRunner.PairedProfileInSlot(game, slot, a, b, factionInSlot, candidateFaction)` returns B only when the slot is the candidate's layout slot `game % 2` and plays the faction, else A. In a cross cell such as `skai_vs_water` one game of each pair is then baseline against baseline and the other puts the candidate on Water against a baseline Skai, with the pair's seed and seats, so the pair compares the two Water seats against an identical opponent; in `water_vs_water` the layout is unchanged. The record keeps `candidate_slot` (the layout slot), names the profiles that actually played in `profile_slot0` and `profile_slot1`, and gains `"candidate_faction":"<id>"` after `candidate_slot` (only when the flag is given; without it no byte changes). Workers, the spot check and `--trace --paired` pass the flag through. `--wave-observe` (only with `--behaviour`) adds `WaveMetricsCollector` to the summary observer: each slot summary ends with a `"wave"` member (opportunity seconds and episodes and their conversion, one row `[tick, wet, strip_supply, strip_visible_supply, pushed_supply, survived, own_lost, enemy_lost]` per Wave cast, rejected casts, damage dealt and taken on own water or dry ground, army value lost over the game and inside `wave_trade_window_seconds`); its four settings (`wave_valid_min_supply`, `wave_contest_radius_tiles`, `wave_survival_seconds`, `wave_trade_window_seconds`) are in `ai_eval.json`. The collector is read-only like the other metrics: with the flag off every record, line and exit code is as before, and with it on the state hash and play signature are unchanged.
- **Resumable long runs** (tool-side, no effect on any record). `RTS_CHUNK_GAMES=<n>` (games per worker call, 1 upward) overrides `chunk_games` for `--behaviour` and `--balance`, and `RTS_WORKER_CACHE=<folder>` keeps each finished worker's output lines in that folder (one file per distinct worker argument list) and reuses them on a rerun, so a killed run resumes from the games already played. Both unset: nothing changes.
- **`econ=` trace column** (specs/ai_economy_calc.md 2.4): the sample line of a player whose profile has `use_economy_calc` true ends with `econ=w<wanted>/n<depot net>/l<lead ticks>` from `AiMemory.EconomyNote`; every other profile's trace is unchanged.
- **`--balance`** plays one profile in both slots (`scripts/ai_eval/balance_report.json`), adds the fight predictor's accuracy (the `--fights` sweep, or `--fights-from`) and writes `balance.jsonl` (meta line, games, predictor line) and `balance.md`: faction matrix, opening matrices, unit use, mechanic use, unspent resources and the four trust checks (`balance_use`, `balance_predictor`, `balance_unspent`, `balance_openings`; every bar is a placeholder in the data file). stdout: four `CHECK balance_<name> PASS|FAIL|NOT_MEASURED <detail>` lines and `BALANCE profile=<id> games=<n> decided=<n> distinct=<n> checks_passed=<k> of=4`. `--from <balance.jsonl>` re-renders the report without playing, byte for byte. Exit 0 (failed checks included), 2 a check failed and `--strict` was given, 3 spot check.
