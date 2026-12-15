<!-- rts/docs/specs/README.md -->
<!-- Index of the implementation specs (Phase 1 plan step 3 and Phase 2 plan step 3) and the cross-spec decisions they share: step order, state-hash order, the speed chain, the effective movement layer and the small edits each spec asks the coordinator to make in code it owns. Part of rts/docs; read with docs/PHASE1_PLAN.md, docs/PHASE2_PLAN.md and ADR-006/007. -->
# Implementation specs

Written by the Opus designer ("plan heavy, build light"); Sonnet builders implement each one without further design help. Every spec has the same sections: purpose and design-doc source, data, state (with hash order), per-tick algorithm, commands and events, interfaces, acceptance tests, open questions (the campaign spec adds the tutorial's data as its own section). Numbers the design doc does not give are marked **placeholder** and live in data.

## Phase 1 (wave B, built)

The specs build on the wave A code (terrain grid, flow fields, combat, `ISpeedModifier`, `IDamageModifier`, `Unit.LayerOverride`, `Unit.StatusSpeedMultiplier`).

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [statuses.md](statuses.md) | Grounded, Slowed, drench counter; drives `Unit.EffectiveLayer` and `Unit.StatusSpeedMultiplier` | 5 | movement, combat (built) |
| [momentum.md](momentum.md) | Skai Momentum mechanic | 5 | statuses, `LastSelfMoveTick` |
| [flooding.md](flooding.md) | Water flooding, tides, waves | 8 | terrain (built), `WaterTeam` amendment |
| [fog_of_war.md](fog_of_war.md) | Per-team vision with the high-ground rule | 10 | terrain (built), statuses |
| [skirmish_ai.md](skirmish_ai.md) | Skirmish AI player controller | 11 | economy, HQ, vision |

## Phase 2 (PHASE2_PLAN.md step 3)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [planetary_cycles.md](planetary_cycles.md) | Planetary Cycles (240 s, 60 s warning, Windstorm, Quake, Core surge), Core capture, holder's pick, no repeated play style, the 8-minute Core win | 4 | combat, HQ, teams, AI (built) |
| [balance_harness.md](balance_harness.md) | Batch harness: N games per matchup per map in parallel processes, win rate with interval, match length, HQ time-to-kill, hard limits, Markdown report, exit codes | 5 | AI (built), cycles (step 4) |
| [campaign_scripting.md](campaign_scripting.md) | Missions as data (objectives, conditions, triggers, scripted commands), loader, runner, host signals, headless MissionRunner, tutorial 1 | 8 | cycles' `pick_cycle` and optional cycle list (step 4) |

Build order for Phase 2: planetary_cycles first (it changes the step order, the hash order, `SimulationConfig` and the content digest that the other two rely on); then balance_harness and campaign_scripting in either order or in parallel (they touch different folders; both need the `CommandScript` / `SimulationConfig` edits from step 4).

## Rule changes (P-003, 16 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [p003_rules.md](p003_rules.md) | Package A: uphill ranged penalty, armed workers with armed-first targeting, ranged hit delay (pending-hit queue), Shellback dome shield. Package B: unit separation with keep-right sidestep and crowd arrival | P-003 | combat, movement (built); build A before B |

## Skirmish AI v2 (16 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [skirmish_ai_v2.md](skirmish_ai_v2.md) | A: Perch and Pearl Depots, doubled common fields, expansion fields on all three maps, greybox 180-degree fix. B: AI expansion by depot and by HQ relocation, anti-freeze rules. C: production mix fix (failing test first), home rally, attack groups, Defend hysteresis, finishing low HQs. D: `--ai-check` exit criteria on the 18 review scenarios | after the AI trace review | skirmish AI, economy, HQ (built); build A, B, C, D in order |

## Skirmish AI v3 (P-004 stages 1 to 3, 17 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [skirmish_ai_v3.md](skirmish_ai_v3.md) | A: harness `--ladder` (profile A vs B, both seats, 65 percent of at least 200 decided games) and `--response` scenarios, Reef Runner water scout. B: scouting and the enemy model. C: fight predictor, counter-mix from unit data, tech on demand, static defence, rare priority. D: predictor-driven attacks and retreats, target choice and worker harass, measured defence, unit control. Versions coexist by profile switches (`aggressive_s1` to `_s3`); no `rts/src/Sim` change | P-004 | skirmish AI v2 packages A to C (built); build A, B, C, D in order |

## Skirmish AI v4 (P-005 part 2, the AI as a balance tool)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [skirmish_ai_v4.md](skirmish_ai_v4.md) | F: raid response (workers leave dangerous fields, defence holds at home when outmatched with the HQ counted, worker losses earn a raid tower), forgetting depleted fields and unreachable sites. S: play signature per game, distinct-game counts and intervals over distinct games, mirror and cross-faction rows, `dome_absorbed` stalemates in `--fights`. A1 to A5: `requires` hygiene and chains, waves, Downdraft, Tidecaller support, standing on water against flyers, blast aim, structure multiplier in the predictor, wall breach and the `wall_in` scenario, `--fights` cast control and ablation ladders. R+L in its own spec (next row). Profiles `aggressive_s4f`, `aggressive_s4`; no `rts/src/Sim` change | P-005 decisions 10, 11 | skirmish AI v3, combat mechanics, walls and tech (built); build F and S (either order), then A1 to A5 |
| [skirmish_ai_v4_rl.md](skirmish_ai_v4_rl.md) | R: a second seeded generator per AI (independent per seat), base army mix within a band, expansion clock and attack edge jitter, all from data and off in old profiles. L: named openings per faction plan (build order, mix, timings, handover), drawn by weight at match start, four per faction. H: `opening0`/`opening1` in game records, an Openings table and warnings in `ladder.md`. Gate: 80 percent distinct games per cell, not weaker than `aggressive_s3` in mirrors, no opening above 40 percent use or outside 35 to 65 percent in mirrors. Also how package F's options are re-measured. L-R: the two rush openings reworked into pressure openings that expand at once (data only; evidence in reports/ai_v4_rush). Profile `aggressive_s4r`; no `rts/src/Sim` change | P-005 option R and L | skirmish AI v4 package S (built); build R-1, L-1, then L-2 and H-1, then L-M, then L-R |

## Missing roster (18 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [missing_roster.md](missing_roster.md) | Thunderhead, Tidecaller and Leviathan unit files (placeholder stats from stated rules), AI pool guard for unarmed units, re-measure of WC-3; no `rts/src/Sim` change | after WC-3 | skirmish AI v3, worker construction (built); build R-1, R-2, R-3 in order |

## Combat mechanics (P-005 decisions 3, 6, 7, 18 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [combat_mechanics.md](combat_mechanics.md) | 1: area damage (`weapon.splash_radius_tiles`, flat, enemies only, blast at landing, dome-aware). 2: per-weapon `structure_damage_multiplier`. 3: `can_target_air_on_water` (hits flyers only while standing on a flooded tile). 4: Downdraft as a core `grounding_ability` with the `cast_grounding` command. All numbers are placeholders; no new step | P-005 | combat, statuses, flooding (built); build 1, 2, 3, 4 in order, sim-reviewer after each |

## Equal-value fights (P-005 option M, 18 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [micro_benchmark.md](micro_benchmark.md) | Harness `--fights`: equal-value army fights without strategic AI (attack-move, both seats, flat, high ground, flooded and choke arenas), value-exchange matrix, design-rule checks 1 to 6 with the 15 s Rooted HQ floor, the matchups file (rule 7) outside the content digest; no `rts/src/Sim` change | P-005 decision 9 (built first) | balance harness (built); build F0 to F4 in order |

## Player interface (21 Nov 2026, PC session)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [player_interface.md](player_interface.md) | Unity packages UI-0 to UI-10: local command path and session recording, resource bar, train, build, wall drag, abilities, fog, event drawing, timeline and cycle pick, Core, surrender and match end; sim gaps and open questions | 9 | everything built so far; research slot waits for P-007 |
| [player_interface_2.md](player_interface_2.md) | Unity packages UI-12 to UI-15: skirmish setup with a local AI opponent (AI commands through the session recorder), main menu and match flow, minimap, replay playback; four verification scripts; cloud gaps G1 to G3 and open questions | 9 | G1 (Rts.Ai Unity package) before UI-12, G3 (ReplayPlayback) before UI-15 |
| [player_interface_3.md](player_interface_3.md) | Unity package UI-16: play a campaign mission (tutorial_01): Tutorial menu entry, Rts.Campaign as a Unity package, host call order with MissionRunner and the replay recorder, cue, objective and hint drawing, camera and selection signals from the step loop, mission end screens; no cloud gaps | 8, 9 | UI-13 (menu flow) |

## Shared decisions (resolved across specs)

**Step order** (the `Simulation.cs` header is authoritative; Phase 2 adds step 9, the coordinator makes the edit): 1. clear events; 2. apply commands in (issuer, sequence) order; 3. statuses (`StatusSystem.BeginTick`); 4. HQ timers (`HqSystem.Step`); 5. movement, then separation (`UnitSeparation`); 6. combat; 7. economy; 8. faction mechanics in ascending ordinal ID (`flooding` before `momentum`); 9. **cycles and Core** (`CycleSystem.Step`: out-of-match sides, presence, capture, hold accrual, Core win, lock, shift and quake paths, quake damage); 10. vision recompute; 11. state hash every interval; 12. advance the clock. A status applied by combat on tick t wipes Momentum on tick t and changes movement from tick t+1; a cycle that starts on tick S changes movement and combat from tick S+1; the hash and the AI read end-of-tick vision and Core state.

**State-hash order**: content digest (definitions, tuning texts except `harness.json` once the balance_harness request is done, the map including its quake paths, then the cycle definitions), clock, RNG, ID allocator, players, units (each unit writes `... SpawnTick, HasLayerOverride, LayerOverride, StatusSpeedMultiplier, LastSelfMoveTick, CooldownTicksRemaining, AttackTarget, IsAttackTargetForced, IsAttackMoving, AttackMoveGoal, HqState ..., gather and production fields ...` and ends with `ConstructionTicksRemaining, ShieldPool, ShieldDown, ShieldLastAbsorbTick, GroundingReadyTick, UnitStatusSet`; players also write resources and supply), **pending hits** (`PendingHitQueue.WriteHash`, P-003 package A: count, next sequence, then per entry in (land tick, sequence) order land tick, sequence, attacker, attacker owner, target, damage, applies-drench, source definition ID, splash damage, splash layers, blast fallback position), terrain (each tile writes `WaterTeam` after `WaterDepth`), vision (per team: visible then explored bits), resource fields (remaining amount per field), **cycles and Core** (`CycleSystem.WriteHash`, planetary_cycles.md section 3), mechanics in ID order (flooding wave cooldowns, Momentum stacks, Tailoring: Attunement entries, hit-buffer count 0, raised tiles (index, expiry, team) and raise cooldowns (caster, ready tick), each after its count; earth_faction.md 2.6), damage-modifier IDs, speed-modifier IDs (both ascending Id; Phase 2 adds `cycle` to both lists), incoming-hit hook IDs (Earth C2; listed here with the other IDs), shot-fired hook count and IDs (only when at least one shot hook is registered; fire_faction.md FC-1), hand-over policy. AI memory and mission state are not simulation state; their determinism is proven by harness and mission-runner hashes.

**Speed chain**: `MovementSystem.StepLength` (built) is the only place speed is computed: `((base * terrain) * status) * speedModifiers...`, left to right in Fix64 because truncating multiplication is not associative. Terrain = `TerrainGrid.SpeedMultiplier` with the owner's team (own-team water does not slow own ground units); status = `Unit.StatusSpeedMultiplier`, the strongest active slow; modifiers = registered `ISpeedModifier`s in ascending ordinal ID (`cycle` for Windstorm, `economy.carrying`, `momentum`). Damage follows the built `CombatSystem` chain with `IDamageModifier`s in ascending ID (`cycle` for Core surge, then `momentum`). Weapon range has one hook: `CycleSystem.EffectiveRangeTiles` (Windstorm), used for both fire reach and acquire reach. Flow-field costs use the terrain factor only.

**Effective movement layer**: the built `Unit.EffectiveLayer`; only `StatusSystem` sets or clears `LayerOverride`. Movement, combat targeting, vision (airborne sight only while Air), the water speed rows and every cycle effect (Windstorm speed and range, quake relocation) use it; flooding's healing uses the definition layer.

**What counts as "moving"** for Momentum: `Unit.LastSelfMoveTick`, written only by `MovementSystem` when it moves a unit toward its `MoveTarget`. Wave pushes, landing relocation and quake-path relocation do not count.

**What counts as "slowed"** for Momentum: only the Slowed status; water terrain slows do not wipe stacks.

**Water ownership**: `TerrainTile.WaterTeam` (`TeamId`, `None` when dry). Water of different teams never mixes; allies share water as they share vision.

**Teams, not players, hold the Core**: presence, capture, holding and the Core win are per team; any Active player of the holding team may pick the next cycle; the Core win defeats every in-match player of the other teams with cause `core_held`.

**Durations and rates**: seconds become ticks once at match start with `MatchClock.SecondsToTicks` (round to nearest); 0 ticks is a load error where a duration must be positive. Per-second rates become per-update amounts by the formula each spec gives, in the bracket order given.

**Hosts and the command pipeline**: AI controllers, mission runners, the balance harness and test inputs all run between steps, read events and read-only state, and submit commands for the current tick or later. Each owns its own sequence counters and only issues as the slots it controls (the script issuer 255 for setup and mission scripts).

## Requests to the coordinator (code it owns)

Phase 1 (handled during Phase 1): `Simulation.cs` steps and vision; `MovementSystem.LastSelfMoveTick`; ADR-006 `WaterTeam`; `CombatSystem` drench and vision gating; flow fields and own-team water.

Phase 2 (from the specs above; each gets a sim-reviewer pass):
1. `Simulation`: `Cycles` field, `CycleSystem.RegisterModifiers` and `OnMatchStart` in `Start`, step 9, hash after resource fields, cycle definitions in the content digest; update `DeterminismTests.GoldenFinalHash` once (planetary_cycles.md 2).
2. `SimulationConfig`: optional cycle list (null or empty disables Planetary Cycles).
3. `CombatSystem`: `CycleSystem.EffectiveRangeTiles` at the two range reads.
4. `DataLoader`: cycle `effects`, map `quake_paths`, the two-play-style check; `MatchTuning`: `core_win_min_teams`, `quake_path_relocate_radius_tiles`, strict warning-shorter-than-interval check; `EconomyTuning`: `starting_worker_count`; `HarnessTuning`: the batch keys (balance_harness.md 2).
5. `Tuning.SourceDigest`: leave `harness.json` out (no simulation system reads it).
6. `CommandScript`: `pick_cycle` in the core kinds and the public `ParseCommandObject` entry point (campaign_scripting.md 2).
7. New `Rts.Sim.Data.StandardMatchStart` (balance_harness.md 2).
8. CLAUDE.md folder layout and `RtsGame.sln`: `rts/src/Campaign`, `rts/tools/MissionRunner`; CI: `balance-batch` job, tutorial double run, JSON validation of `rts/campaign`.

## Changelog

Builders do not edit `docs/CHANGELOG.md`; they hand their bullets to the coordinator.

## Rule changes (worker construction, 18 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [worker_construction.md](worker_construction.md) | A build order names a worker; it walks to an explored site, spends `worker_placement_seconds` there, then the structure appears and builds alone. Refunds on every cancellation, pending orders count in supply and the static defence cap. WC-1: Sim, scripts, Sim tests, re-pinned hashes. WC-2: AI, harness. WC-3: AI re-baseline (report only) | worker construction | economy, HQ, vision (built); build WC-1, WC-2 on one branch, then WC-3 |

## Walls and tech prerequisites (P-005 decisions 5 and 8, 18 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [walls_and_tech.md](walls_and_tech.md) | W: worker-built walls (`is_wall`, new `TileBlockers.BuiltWall`: blocks ground and water movement and flood flow, keeps water already there, hidden in fog for the AI, Quake damages it), Wind Baffle and Coral Wall. T: `requires` list on any definition (`missing_prerequisite` on train and build orders only), Storm Spire gates the Thunderhead, Reef Workshop the Leviathan, AI rule T2. G: gates (`is_gate`, `TileBlockers.Gate` with a hashed `GateTeam` per tile, per-team flow fields while any gate stands). D: drag to place (`build_wall_line` command with a tile list, per-worker hashed tile queue paid up front, `WallLine.Rasterise`, `BuildLineTileSkippedEvent`). F: flood-bound water flyer, option only, **not approved for build**. All numbers placeholders; no new step; W, T and G add no command | P-005; G and D developer request | worker construction, combat mechanics (built); build W, then T (built), then G, then D, sim-reviewer after each |

## Field saturation (developer decision, 18 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [field_saturation.md](field_saturation.md) | SAT: gather slots per field (`gather_slots_per_common_field` 3, `gather_slots_per_rare_field` 2), `GatherState.Waiting` with a hashed first-come queue tick; every hash moves. SAT-M: re-baseline. AI-E: worker caps, depots and rare cap from the slots (`aggressive_s5`). AI-P: producers at expansions, static defence by threat. AI-H: harass speed relative to the enemy's chasers. AI-HQ: relocation to the best field cluster | developer decision 18 Nov 2026 | economy (built); build SAT, SAT-M, then L-R and the AI packages in the order of its section 10 |

## Balance measurement (P-006 packages M and C first half, 21 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [balance_measurement.md](balance_measurement.md) | M: paired ladder games with an exact sign test, stated power (MDE) and the verdict NO_MEASURABLE_EFFECT, an opponent pool with forced openings (`AiProfile.WithForcedOpenings`, the only `rts/src/Ai` change), behaviour checks over per-game summaries, the standing `--balance` report. C (first half): `--predict-fights` scores `FightPredictor` against the `--fights` sweep, with a proposed fix-or-simulate rule. No `rts/src/Sim` change, no change to AI play | P-006 | balance harness, fights, opening library (built); build M1, M3, M4, M5 in order, C in parallel before M5 |

## Fight predictor v2 (P-006 package C second half, 21 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [fight_predictor_v2.md](fight_predictor_v2.md) | A deterministic lane simulation (`FightSim`, `rts/src/Ai`) behind the profile switch `predictor_model` (`formula` in every existing profile; candidate `aggressive_s5_fp2`, ablation `aggressive_s5`); held-out fight set (`heldout.json`: new army values, AI mixes, uneven sizes, damaged-army snapshots) with bars B1 to B7 and C1 stated before results; attack ledger and mirror-only paired ladder. No `rts/src/Sim` change, no number changes | P-006 | `--predict-fights`, `--ladder --paired` (built); FP2-1 and FP2-2 in parallel, then FP2-3, then FP2-4; sim-reviewer on `FightSim` |

## Budget queues (P-006 package B, 21 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [ai_budget_queues.md](ai_budget_queues.md) | Six AI spending queues (economy, expansion, production, army, tech, defence) with per-resource weights; accounts capped at the head item and released when a queue has nothing to buy; a defence spending ceiling; a rare-surplus boost of rare-cost units. Replaces rule R and the defence value-share check behind `use_budget_queues` (off in every existing profile; candidate `aggressive_s5_b`, ablation `abl_s5b_no_b`). Two harness checks (`workers_at`, `first_drop_off`); behaviour bars, then the stage-1 pool gate. No `rts/src/Sim` change, no number changes | P-006 | behaviour checks, `--balance`, `--pool` (built); build B0 and B1 in parallel, then B2; sim-reviewer on B1 |

## Research and unlocks (P-007 option a, 21 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [research_and_unlocks.md](research_and_unlocks.md) | Research items queued at the Storm Spire and Reef Workshop through `train_unit` and the production queue; a finished item sets a per-player flag that `requires` can name. Equal trees (two items, 50 common and 300 rare per faction, placeholders); Stormcaller, Thunderhead, Brinecaster and Leviathan gated. R1: sim, data, loader, queries, the AI kept playing without research. R2 (later): the AI researches behind `use_research`, harness accounting | P-007 | package T (built); R1 now, R2 later; sim-reviewer on each |

## Interface support (player_interface.md section 4, 21 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [interface_support.md](interface_support.md) | Simulation gaps for the Unity HUD: I1 placement query shared with `build_structure` (fog-safe), I2 wave preview shared with `cast_wave`, I3 ability names in unit data, I4 `cancel_production` with full refund (units and research), I5 `set_rally_point`; no pins move | 9 | player_interface.md; I4 after research R1 |

## AI mechanic use (P-006 package A, 22 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [ai_mechanic_use.md](ai_mechanic_use.md) | The skirmish AI casts Downdraft and the wave, trains and trails Tidecallers (and Stormcallers), breaches enemy walls, and walls in its base with walls and gates, behind `use_casts`, `use_support_units`, `use_wall_breach` and `use_walls` (off in every profile; candidate `aggressive_s5_m`). HQ Last Stand gets no rule (off in tuning). Packages P1 to P5, measurement bars fixed before any run; no Sim change, no pin moves | P-006 A | research_and_unlocks.md R2 (built); sim-reviewer on each package |

## AI production and raid defence (22 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [ai_production_defence.md](ai_production_defence.md) | The reported causes of Skai's 72 of 72 over Water checked in the code (section 0); harness metrics first (worker losses, losses within 60 s of training, unanswered raid seconds, producers and capacity per income, mean bank), then four faction-neutral rule packages behind `use_production_capacity` (rules RR, PC; replaces rule X), `use_supply_ahead` (SA), `use_raid_workers` (RS, RW) and `use_raid_response` (RA), off in every profile, candidate `aggressive_s5_pd`. Behaviour bars per faction and matchup fixed before any run; no win-rate target; no Sim change, no unit number change, no pin moves. Revision 2 (section R2): diagnosis of run C1 and a raid-rule delta (closed fields kept per raid, raids kept alive by visible raiders, hits on units dead between thinks, a sticky per-raid answer, a fresh common-full test) plus a reported-only overrun cut | P-006 (slices of E and S) | ai_mechanic_use.md (built); sim-reviewer on each package |

## AI economy by calculation (P-006 package E, 23 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [ai_economy_calc.md](ai_economy_calc.md) | Worker caps (rule EW) and the depot trigger (rule ED) from the income a worker or depot adds over one horizon (`economy_horizon_seconds`) against its cost, from slots, trip time, walk distance, cost and build time; replaces AI-E's walk cover and 80 percent trigger behind `use_economy_calc` (off in every profile; candidate `aggressive_s5_e`, a copy of `aggressive_s5`). Harness metrics (E0) and a harness-only best-schedule search per game (E-OPT); six behaviour bars against `aggressive_s5` on `prototype_1v1` fixed before any run, none a win rate; no Sim change, no pin moves | P-006 E | field_saturation.md AI-E (built); sim-reviewer on E1 and E2 |
| [ai_threat_map.md](ai_threat_map.md) | One threat map (own and remembered enemy strength per cell, fading with distance, built from the fogged view and memory, not hashed) behind `use_threat_map`, and its first two readers: rule TS replaces `IsUnsafe` at every call site (`use_threat_safety`) and rule TH picks the harass target and way by strength (`use_threat_harass`); off in every profile, candidate `aggressive_s5_s` (a copy of `aggressive_s5`). Harness depot-life and harass metrics and a paired sign test with a stated power; bars per rule against `aggressive_s5` on `prototype_1v1` fixed before any run, none a win rate. Raid response, tower base, producer placement and HQ moves are later packages; no Sim change, no pin moves | P-006 S | ai_economy_calc.md (written); sim-reviewer on S-MAP, S-TS, S-TH |

## Roster numbers (24 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [ai_kite_correction.md](ai_kite_correction.md) | Kite correction in the skirmish AI's fight prediction (Q-2 of `ai_reef_runner_defence.md`): the formula predictor believes the AI's own kite rule D.6.2 (same range-gap and speed-ratio keys, base speed), so a unit a ranged enemy would kite deals a fraction of its damage to it. Optional faction-plan key `predictor_kite_factor` (absent = off), read only by the predictor mix; on only in the Water plan of a new candidate `aggressive_s5_kite`. Packages K-1 (Rts.Ai, profile, tests, sim-reviewer), K-H (`--predict-kite-factor` accuracy check), K-B (paired bars on base seed 20261201: Water wins against Skai primary, guards). No pin moves. | AI work resumed (developer decision 25 Nov) | Reef Runner weights in `aggressive_s5`; `--paired-faction` and checks of `ai_reef_runner_defence.md` RR-M |
| [ai_reef_runner_defence.md](ai_reef_runner_defence.md) | The Water skirmish AI trains Reef Runners for field defence. From the code: the first raid is met by the base composition before the counter-mix has any confidence, and Water's compositions hold no Reef Runner (the predictor ranks the Pummeler first because it does not model kiting). Change, data only: Reef Runner weight 30 in Water's main mix and all four openings of a new candidate profile `aggressive_s5_rr` (RR-1). Harness package RR-M: `--paired-faction` and the checks `won`, `worker_losses_pre_overrun`, `army_supply_ratio_at`, `trained_unit`. Faction-paired sign-test bars with stated power, fixed before any run, on a seed the designer never ran (RR-B). Every trial is listed, including the predictor kite correction (Q-2). No Sim or `rts/src/Ai` change, no pin moves. | Developer request (24 Nov) after roster_numbers_1 | `roster_numbers_1.md`, `balance_measurement.md` (paired ladder), `ai_threat_map.md` 7.3 (paired behaviour test) |
| [roster_numbers_1.md](roster_numbers_1.md) | Fight-level diagnosis of Water against Skai in the first 300 s (Water wins equal-cost meeting fights; under the AI's kite rule the Pummeler loses by 0.6 to 0.7; the Tidepool trains no unit that beats Skai's early units in the AI's fights) and one number change: Reef Runner `max_health` 60 to 66. Bars on held-out army values, guards, the AI run as information only, one revision round, the pins it moves. No new unit. | Roster reopened by the developer (24 Nov) | Fight mode (`micro_benchmark.md`), `--fight-settings` (`fight_predictor_v2.md` 5.1) |
| [roster_numbers_2.md](roster_numbers_2.md) | A Water buff (developer decision 27 Nov). The numbers gap: income and production are level to 180 s; the gap opens at 210 to 300 s in kited Pummeler trades; after 300 s Water has no dry-ground answer to the Roc Rider (the Spoutling loses by 0.72). In nine trials (36 games each, seed 20261127), no number package moved AI wins (0 of 36; 1 of 36 at the largest dose). Change, data only: Shellback `build_seconds` 28 to 20; Spoutling damage 5 to 10 and health 70 to 90. Confirming run fixed before any game: data-paired sign test on base seed 20261203 against `aggressive_s5` (Water wins primary, expected NO_MEASURABLE_EFFECT), a straight-fight ceiling, mirror guards, response suite, suite green, re-pins. No new unit (section 7). | Roster reopened for numbers (27 Nov) | `roster_numbers_1.md`, `ai_kite_correction.md` 5.3 (power table) |
| [ai_midgame_window.md](ai_midgame_window.md) | The skirmish AI in the 210 to 450 s window, where Water's AI loses to Skai's (Q-5 of `roster_numbers_2.md`, developer decision 27 Nov). Six traces: every traced Water attack at 240 s lost 2 to 3 times what it killed, and some home defences lost as badly. Both sides sit at their supply cap, but supply ahead (rule SA) hurt Water in a trial because Skai gains more from it. Roc Riders are 0.28 to 0.45 of Skai's army at 450 s and come after the swing. Two general rules behind optional profile keys, on only in candidate `aggressive_s5_mid`: FK (`fight_kite_factor`: attack, retreat, defence, harass and placement decisions believe the kite rule D.6.2) and DH (`use_defence_hold`: a measured defence predicted short holds at home, as rule RA step 3). Packages MG-1 (Rts.Ai, profile, tests, sim-reviewer) and MG-B (base seed 20261209). Bars use self-play pairs: Water wins primary, Water army at 450 s as the mechanism, income to 300 s as the stated risk. Guards: head-to-head and mirrors against `aggressive_s5`, the response suite and variety. Trials: in self-play the Water army at 450 s was better in 20 pairs and worse in 4; head to head 13 / 11, with income worse. Expected NO_MEASURABLE_EFFECT on wins. No pin moves. | AI work (developer decision 27 Nov) | `ai_kite_correction.md` (kite term), `ai_production_defence.md` (rule RA hold), `roster_numbers_2.md` (data baseline) |
| [response_suite_guard.md](response_suite_guard.md) | Proposal (developer decides; nothing changes by itself): the response suite as a guard. Noise on `main` with `aggressive_s5` over 6 to 13 seeds: six scenarios give the same verdict on every seed, both turtles are near coin tosses (7 and 8 of 13), `roc_rush_water` and `worker_raid_water` flip about 1 in 6; the four recent verdict flips read as noise (bimodal first push at about 390 s). Proposed guard RG: 8 paired seeds per scenario on a fixed base seed, per-scenario sign test at 0.01 and pooled at 0.05 (false alarm about 0.03 against 0.43 to 0.57 for the single-game guard; 160 games). Packages RG-1 (seeded response runs), RG-2 (`--response-guard` verdict), RG-3 (tests). Default until decided: single-game guard unchanged. | Developer request (27 Nov) after three verdicts decided by one flip | `skirmish_ai_v3.md` A.4, `balance_measurement.md` (sign test, `SeedDerivation`) |
| [ai_water_fixes.md](ai_water_fixes.md) | Two Water AI faults traced on spent seeds (`reports/water_ai_diagnosis/`). **A:** the Leviathan is chosen and its research done in 69 of 72 games, but it is unlocked at a median of 363 s, after the overrun (325 s). It is then never paid for: the one-think hold of rule R, a mix weight of about 30 of 1,000 outside spikes, and a bank near 0. Brinecaster Plans go first in 11 of 19 Leviathan-opening games. **B:** with more mobile anti-air (V1) Water attacks 30 s earlier at less supply, because token flyers in the enemy model no longer veto `PredictedAttack`. It is not a spending shift. Three rules behind optional keys, on only in candidate `aggressive_s5_w`: HC (`production_commit_seconds`: the waiting head stays the head), RF (opening `research_first`), SG (`attack_min_seen_supply`: no predicted attack before enough enemy army has been seen). Packages WF-1 and WF-B (seed 20261213; head to head primary, self-play and V1-data secondary, RG). Expected: no measurable win effect, more Leviathans, V1's 300 s collapse reduced. | AI work (developer, Q-3 of `proposals/water_dry_ground_anti_air.md`) | `ai_midgame_window.md` (pattern), `research_and_unlocks.md` (RQ-1), `response_suite_guard.md` (RG) |

## Phase 4: Earth (30 Nov 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [earth_faction.md](earth_faction.md) | The Earth faction: identity from the 11 design-doc fragments the repository holds; the Tailoring mechanic (`tailoring`): Attunement (per-type resistance, +1% per hit to 30%, fading 5% per 10 s), Recasting at the Shaping Structure (15 s, 25% fee plus any upward cost difference, through the station's production queue), raised ground that floods run off (proposal); roster of 6 units, the Titan HQ and 8 buildings in the existing unit fields, two research items (tree equal to Skai's and Water's); paper fight arithmetic against both factions and a stated relationship to kiting; three faction-neutral core changes (C1 queue entries carry their own length and price, C2 `IIncomingHitHook`, C3 weapon key `air_damage_multiplier`, revision 2.1); packages E1 (hooks, all data, one re-pin), E2 Attunement, E3 Recasting, E4 AI plan and harness cells, E5 raised ground, E-M measurement (fight bars, AI cells read for the Skai-beats-Water question), E-U Unity hand-off, E-A art; 13 open questions with defaults | Phase 4 | research_and_unlocks.md, combat_mechanics.md package 4 (`grounding_ability`), flooding.md (`Displace`), momentum.md (hook pattern); sim-reviewer on E1, E2, E3, E5 |

## Phase 6: Fire (3 Dec 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [fire_faction.md](fire_faction.md) | The Fire faction, revision 2 (3 Dec 2026; coordinator's calls under the developer's 3 Dec delegation, art left to the developer): the named roster of P-008 (Stoker, Ember Slinger, Slagfist, Skyburner, Magma Mortar, Pyroclast, the Caldera HQ, seven buildings, two research items) on revision 1's measured frames, not re-measured; the Scorching mechanic (`scorching`): hits of listed splash units burn the struck tile for a while (enemy slow, a burn that never kills, shallow water boiled), kept in mechanic state; Burnout, an active unit ability (command `burnout`: a quarter of maximum health for 6 s of speed x1.3, damage x1.5 and scorching shots, 30 s cooldown, keyed by unit ID with a replacement rule); one faction-neutral core change (FC-1 `IShotFiredHook`); packages F0 (hook, no pin), F1 (all data including Burnout keys, the one re-pin), F2 Scorching, F3 Burnout (command, codec, parser; `fire_smoke` only), F4 AI plan with anti-air floor AI-1, three openings and rule BU on one generic ability-use path (plan block `abilities`), F-P headless playable-build check, F-M bars fixed first (fight bars and AI-game gates incl. Burnout use; they gate "balanced", not the playable build), F-U Unity hand-off, F-A art | Phase 6 | proposals/P-008, earth_faction.md (C2 pattern, C3 `air_damage_multiplier`, E-M method), flooding.md (`SetWater`), momentum.md (speed- and damage-modifier pattern), ai_mechanic_use.md (casts), ai_earth_abilities.md (shared ability path); sim-reviewer on F0 to F4 |

## AI uses Earth's abilities (3 Dec 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [ai_earth_abilities.md](ai_earth_abilities.md) | The skirmish AI uses every active Earth ability through one generic ability-use path (rule AB, optional faction-plan object `abilities`; Fire's Burnout joins with data and one decision rule): Gravity Spire grounding without `use_casts`, Raise Ground under the densest visible enemy ground group (home-weighted, cooldown- and fog-aware), Recasting at a Shaping Structure to close a layer gap between the army and the counter-mix (air in practice), with hysteresis, no recasts near enemies and fee checks; Guardians kept as casters through rule SU's code, three Earth openings (one with the Siege Beast). No `rts/src/Sim` change; Skai-versus-Water and `aggressive_s3` pins stay; packages A1 to A5 and measurement A-M with use checks fixed first; 12 questions on coordinator defaults | Phase 4 follow-up | earth_faction.md (E3, E5, E-M), ai_mechanic_use.md (rules CG, SU, RQ-1), skirmish_ai_v3.md (counter-mix); sim-reviewer on every package |

## Water CPU uses the Tidecaller and Wave (15 Dec 2026)

| Spec | System | Plan step | Depends on |
| --- | --- | --- | --- |
| [ai_water_wave.md](ai_water_wave.md) | CPU half of work item 4 of `reports/skirmish_cpu/CLAUDE_IMPLEMENTATION_PLAN.md`: hidden candidates `aggressive_s5_rxdd_tc` (one Tidecaller, escort, new key `support_skip_unaffordable`) and `aggressive_s5_rxdd_tcw` (plus `use_casts`, fixed all aim, no aim draw); harness `--candidate-faction` (Water-only test seat) and `--wave-observe`; predeclared two-run evaluation (384 games, `prototype_1v1`) | Skirmish CPU plan, work item 4 | `main` at `c7b91b8`; re-measure after P-013 and the flood-rule fix land |
