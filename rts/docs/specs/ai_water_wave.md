<!-- rts/docs/specs/ai_water_wave.md -->
<!-- Build spec (15 Dec 2026) for the CPU half of work item 4 of rts/docs/reports/skirmish_cpu/CLAUDE_IMPLEMENTATION_PLAN.md ("Give Water a complete ability path"): two hidden candidate profiles derived from the Standard profile aggressive_s5_rxdd (step 1: one Tidecaller with an escort and a no-stall fallback; step 2: Wave casts at a valid group), one new optional AI key, one draw fix, a Water-only test seat and a wave observer in the balance harness, the unit tests, and the predeclared evaluation with its decision rule. AI and harness code only; nothing in rts/src/Sim, units or tuning changes. Part of rts/docs/specs (index: README.md); built by a Sonnet builder, reviewed by the sim-reviewer. -->
# Spec: Water uses the Tidecaller and Wave (CPU part of work item 4)

Written 15 Dec 2026 by the designer against `main` at `c7b91b8`. Every number below that the Game Design Proposal does not give is a **placeholder**, marked as such, and lives in a data file.

Read for this spec: `CLAUDE.md`; `rts/docs/STATUS.md` (row "4 to 6"); `rts/docs/reports/skirmish_cpu/CLAUDE_IMPLEMENTATION_PLAN.md` sections 4 and 6; `rts/docs/reports/skirmish_cpu/PLAN.md` (coordinator review); the header of `rts/src/Sim/Simulation.cs`; `rts/src/Ai/AiBrainAbilities.cs`, `AiAbilities.cs`, `AiBrain.cs` (`Produce`, `SupportEntries`, `TrainSupport`, `AbilityReady`, `CastWave`, `SupportTrail`, `Army`), `AiVariety.cs` (`IsNeeded`, `Create`, `DrawAttackAdvantageOffset`), `AiProfile.cs` (the `use_casts`, `use_support_units` and `use_safe_defence_pairs` keys), `SkirmishAiController.cs`, `AiWorldView.cs`; `rts/src/Sim/Factions/Water/CastWaveCommand.cs`, `FloodingMechanic.cs` (`CanCast`), `rts/src/Sim/Events/FloodEvents.cs`, `CombatEvents.cs`, `CoreEvents.cs`; `rts/data/units/water/tidecaller.json`, `tidepool.json`, `rts/data/tuning/flood.json`; `rts/data/ai/aggressive_s5_rxdd.json`, `aggressive_s5_rxds.json`, `aggressive_s5_m.json`; `rts/docs/specs/ai_mechanic_use.md` (M2, section 6, 7.2); the harness (`README.md`, `GameRunner.cs`, `BatchRunner.cs`, `BehaviourRunner.cs`, `BatchOptions.cs`, `SummaryObserver.cs`, `SeedDerivation.cs`); tests `AiMechanicTests.cs`, `AiProductionTests.cs` (`Trace`, `Sp14_*`), `ReefDefenceHarnessTests.cs`; reports `ai_m`, `ai_m2`, `ai_pd`, `water_strength` (with `floodobs_Program.cs.txt`), `water_ai_diagnosis`, `ai_water_fixes`, `ai_abilities_a1a2`, `ai_abilities_a3a5`, `ai_abilities_am`, `skirmish_cpu/safe_build` (`PREDECLARED.md`), `skirmish_cpu/raid_exposure`, `skirmish_cpu/raid_observation`.

## 0. Goal and scope

**Goal.** The Water CPU trains one Tidecaller when it can pay for it, keeps it behind its army, never holds production for it, and casts Wave only at a visible group of enemy ground or water army units. Each step is its own hidden candidate profile, measured against Standard (`aggressive_s5_rxdd`) and step 2 also against step 1, with the Water seat as the only seat that changes.

**In scope:** `rts/src/Ai`, `rts/data/ai`, `rts/tools/BalanceHarness`, `rts/data/scripts/ai_eval/ai_eval.json` (harness settings, outside the content digest), `rts/tests`, and a report folder `rts/docs/reports/skirmish_cpu/water_wave/`.

**Out of scope (do not touch):** anything in `rts/src/Sim`; unit, tuning, map and flood data; the Unity half of work item 4 (Wave presentation, PC session); the Water anti-air composition and dry-ground speed (P-013, branch `review/p013-water`); the flood-rule changes (branch `review/flood-rules-fix`); downhill flood or any map/rules comparison; Standard (`aggressive_s5_rxdd`) and every other shipped profile keep their play exactly; no promotion (a passing candidate stays hidden until the developer decides). **Build against `main` as it is.** When P-013 or the flood-rule branch lands, the result of this spec must be re-measured (same commands, a fresh seed) before anyone acts on it.

No simulation change is needed: the Wave command, its cooldown, its events and the AI's view of the cooldown already exist.

## 1. What exists today

### 1.1 The rules, as the simulation has them

| Item | Value on `main` | Where |
| --- | --- | --- |
| Tidecaller cost | 100 common, **25 rare**, 2 supply, 20 s to train | `units/water/tidecaller.json` |
| Tidecaller body | unarmed (no `weapon`), layer `water`, 70 health, speed 3 tiles/s, sight 9 tiles, flood source 0.5 per second (capacity 10) | same |
| Tech requirement | none: no `requires`; trained at the **Tidepool** (`trains` lists `water.tidecaller`), the Water plan's first building (150 common, no rare) | `units/water/tidepool.json`, `ai/aggressive_s5_rxdd.json` build order |
| Wave shape | strip of `wave_length_tiles` 6 along one of 8 directions by `wave_width_tiles` 3 across, starting one tile from the caster's tile (`AiAbilities.WaveTiles`, flooding.md section 5); off-map tiles skipped | `tuning/flood.json` |
| Wave effect | adds `wave_water_depth` 1 to each covered tile that accepts the caster's team; shoves enemy non-air units in the strip `wave_push_tiles` 2 | same |
| Cooldown | `wave_cooldown_seconds` 30 (600 ticks) per caster; starts on the cast tick | same; `FloodingMechanic.TryGetNextWaveTick` |
| Range | no range key: the strip is fixed to the caster; the command's target point only gives the direction | `CastWaveCommand` |
| Rejections | `unknown_unit`, `not_owner`, `not_wave_caster` (definition lacks `can_cast_wave` or the owner's faction has no flood), `out_of_bounds` (target point outside the world), `on_cooldown`, and the direction problems of `FloodingMechanic.WaveDirection` | `Factions/Water/CastWaveCommand.cs` |
| Event | `WaveCastEvent(tick, Caster, Owner, DirX, DirY, TilesFlooded)`; one `UnitPushedEvent` per shoved unit | `Events/FloodEvents.cs` |

A **valid target** for the simulation is any direction from a live own wave caster off cooldown whose target point is in the world; the simulation does not require any enemy in the strip. Whether enemies are there is the AI's choice.

### 1.2 The AI code that already does each part

| Need | Existing key and code | What it does | In Standard |
| --- | --- | --- | --- |
| Train a Tidecaller | `use_support_units` (profile), plan `support_units` (unit ID to army supply per unit), `support_max_per_type` (profile), plan `support_needs` (layers); rule SU, `AiBrain.TrainSupport`, called first in `Produce` | wants `min(support_max_per_type, own complete army supply / per-unit supply)` of each listed unit, 0 while its need is unmet; trains it at the lowest-ID free producer before any composition unit | off (`false`, every `support_units` `{}`) |
| Escort | the same switch; rule ST, `AiBrain.SupportTrail` | every unarmed army unit is controlled by ST: in stance Attack it moves to the armed attack group's mean moved `support_trail_tiles` (3) toward home; in any other stance to the rally point; regroup beyond `support_regroup_tiles` (3) | off |
| Cast Wave | `use_casts`; rule CW, `AiBrain.CastWave` with `AiAbilities.ChooseWave` | each own complete wave caster whose wave is ready after the command delay (`AbilityReady`) scores the 8 strips by the supply of **visible** enemy army units that are not flyers and have a weapon (melee only for the melee aim); casts at the best strip (ties to the lower direction index) when the score is at least `wave_min_enemy_supply` (4); at most `wave_max_commands_per_think` (4) casts per think; the caster is not taken from other rules | off (`false`; aim weights `{ "melee": 100, "all": 0 }`) |
| Aim | `wave_aim_weights`; `AiVariety.Create` | when `use_casts` is on, one per-match draw from the AI's variety stream picks the melee or all aim | no draw (switch off) |
| Hidden units | `AiWorldView.VisibleEnemies` (the vision API only) | every score above reads visible enemies only | n/a |
| Cooldown | `AiUnitView.WaveReadyTick` (from `FloodingMechanic.TryGetNextWaveTick`), `AbilityReady(readyTick) = readyTick <= tick + CommandDelayTicks` | no cast before the cooldown ends, also under lockstep input delay | n/a |

**Why Standard has them off.** They were built as measurement switches for P-006 package A (`specs/ai_mechanic_use.md`, 22 Nov) and turned on together with walls and wall breach only in the candidate `aggressive_s5_m` (and later `aggressive_s5_pd`). STATUS records "the switches stay off in the main AI until the developer decides". Every later profile, `aggressive_s5_rxdd` included, descends from `aggressive_s5`, where they are off. They were never measured alone, nor against an opponent that keeps its own profile.

**What the experiments measured.**
- `reports/ai_m` and `ai_m2` (216 games, `aggressive_s5_m` in **both** seats, all four switches on): the Tidecaller was trained in 0.977 of Water slot-games and Wave was cast in 0.773; **no cast was ever rejected**. These bars measured use, not wins or trades: Skai beat Water 72 of 72.
- `reports/water_strength` (P-013): in Standard-lineage profiles **no Tidecaller is trained and Wave is never cast**, because rule SU is off profile-wide. Water deals only 1 to 6 percent of its damage from its own flood against Earth and Fire and 26 percent against Skai before 450 s. Removing every flood source did not cost Water a measurable amount against Skai.
- `reports/water_ai_diagnosis` and `ai_water_fixes`: Water's problems are when it attacks and what it can afford (rule R holds money for one think only). The candidate rules were dropped.
- `ai_abilities_*`: the generic ability path (rule AB, `abilities` plan object) covers Earth and Fire only. It has no Wave rule.

### 1.3 What can be reused unchanged, and what is missing

Reused unchanged: rules SU (training, needs, max), ST (escort), CW (casting, visible-only scoring, cooldown, per-think limit), `AiAbilities.ChooseWave` and `WaveTiles`, the paired behaviour mode of the harness with `--paired-faction`, the `won`, `income_by`, `army_supply_ratio_at` and `worker_losses_pre_overrun` checks, `RTS_CHUNK_GAMES` and `RTS_WORKER_CACHE`.

Missing, found in the code:

1. **The production stall (step 1).** `TrainSupport`, without budget queues (Standard has `use_budget_queues` false and `use_production_capacity` false), handles an unpaid support unit like this: while any worker is not idle (`_income`), it reserves the unit's full cost and returns `true`, and `Produce` then buys no composition unit that think. With rare below 25 the Tidecaller is never paid, so the reservation repeats every think and **Water's whole army production stops until rare arrives**. The only existing exception, rule RR, needs `use_production_capacity`, which also switches on rule PC. That is a much larger change and is not wanted here. A new key is needed (2.1).
2. **The aim draw moves the opponent-independent random stream (step 2).** `AiVariety.Create` makes the wave-aim draw whenever `use_casts` is on, even when one weight is 0. The variety generator is the same one that `DrawAttackAdvantageOffset` uses each time the army starts massing (`attack_advantage_jitter` 0.15 in Standard). Switching casts on would therefore move every later attack threshold of the Water seat, so a step-2 game would differ from its step-1 game for a reason that has nothing to do with Wave. Fix in 2.2.
3. **The Water-only seat.** Switches are profile-wide. In the paired layout the candidate profile also plays the non-Water seat in half the cross games, and there `use_casts` changes the opponent (Skai's Downdraft rule CG, the extra draw). The harness has no way to give the candidate profile to the Water seat only. Needed: 3.1.
4. **Measurements.** The harness records units trained (`trained`, `first_tick`), the count of Wave uses (`mechanics.wave`), income, army supply samples, worker losses and wins. It does **not** record opportunities, per-cast validity, pushed supply, caster survival, flooded damage, army value lost (trades) or rejected casts outside `--trace`. Needed: 3.2.

## 2. AI changes

### 2.1 New optional key `support_skip_unaffordable` (step 1)

**File** `rts/src/Ai/AiProfile.cs`. Copy the pattern of `use_safe_defence_pairs`:
- Property `public bool SupportSkipUnaffordable { get; }`. Summary: "Rule SU (ai_water_wave.md 2.1): a support entry that cannot be paid from the money free this think is skipped: nothing is reserved, no budget want is recorded, and Produce goes on to the composition. Applies to every rule SU entry (support_units and abilities.casters). Unit: boolean. False (key absent) = off."
- Parse: `SupportSkipUnaffordable = root.TryGetMember("support_skip_unaffordable", out JsonValue? _) && root.RequireBool("support_skip_unaffordable");` No cross-key validation (it is harmless without support entries).
- Add `"support_skip_unaffordable"` to the known-key list passed to `RejectUnknownKeys` (the list containing `"use_safe_defence_pairs"`), and one line to the file header's key list.

**File** `rts/src/Ai/AiBrain.cs`, `TrainSupport`. Change only the "cannot pay" branches. The rule RR branch, the producer and supply checks and the order of entries stay the same:
- budget queues: `if (!BqCanPay(AiBudget.Army, definition)) { if (_profile.SupportSkipUnaffordable) { continue; } BqWant(...); return true; }`
- otherwise: `else if (!CanPay(definition)) { if (!_income || _profile.SupportSkipUnaffordable) { continue; } ...reserve...; return true; }`

Update the method's summary: "with support_skip_unaffordable, an entry that cannot be paid now is skipped (no reservation, no want, Produce continues)."

The effect: the Tidecaller is bought on the first think on which a Tidepool is free and the bank holds 100 common and 25 rare at the start of `Produce`. `TrainSupport` runs before the composition each think, so the Tidecaller gets the first claim on that money. Otherwise production goes on exactly as without support units.

### 2.2 Wave-aim draw only when both aims are possible (step 2)

**File** `rts/src/Ai/AiVariety.cs`, `Create`, the `if (profile.UseCasts)` block:
- When `WaveAimMeleeWeight > 0 && WaveAimAllWeight > 0`, draw as today.
- Otherwise set `variety.WaveAim = WaveAimMeleeWeight > 0 ? WaveAim.Melee : WaveAim.All` **without drawing**.
- Update the comment and the summary of `WaveAim` to match.

No key: the only shipped profiles with `use_casts` true (`aggressive_s5_m`, `aggressive_s5_pd`) have weights 50/50, so their draws and every pinned count (`V1_DrawReproducibility`, `V2_Distribution`, `V2_WallDistribution`) stay as they are, and every other profile has `use_casts` false. This is part of step 2's switch (`use_casts`). Code comment: "a fixed aim draws nothing, so switching casts on does not move the attack-jitter draws (ai_water_wave.md 1.3 item 2)".

### 2.3 Candidate profiles (hidden: no `skirmish_difficulty` key)

Both start as a copy of `rts/data/ai/aggressive_s5_rxdd.json` and change only the lines below. Every changed or added value line gets the comment line format of `CLAUDE.md`, with `Source: rts/docs/specs/ai_water_wave.md 2.3`. Line 1 is the path header, followed by a one-sentence description, as in `aggressive_s5_rxds.json`. Delete the `skirmish_difficulty` line and its comment.

**Step 1: `rts/data/ai/aggressive_s5_rxdd_tc.json`** (`"id": "aggressive_s5_rxdd_tc"`)

| Key | Value (Standard's) | Unit, range | Why |
| --- | --- | --- | --- |
| `use_support_units` | `true` (false) | boolean | rules SU and ST: train and escort |
| `support_max_per_type` | `1` (3) | units, 0 to 20 | "one Tidecaller"; placeholder |
| water plan `support_units` | `{ "water.tidecaller": 12 }` (`{}`) | army supply per unit, 1 to 200 | one Tidecaller from 12 own army supply (the developer-confirmed v4 Q-5 value, ai_mechanic_use.md Q-5) |
| water plan `support_needs` | `{ "water.tidecaller": ["ground", "water"] }` (`{}`) | layer names, 0 to 3 of ground, water, air | developer decision 22 Nov: support units only when what the enemy fields calls for them; Wave pushes only non-air units (needs `use_enemy_model`, true in Standard) |
| `support_skip_unaffordable` (new, after `support_regroup_tiles`) | `true` (absent) | boolean | 2.1: never stall production |

The other plans (`skai`, `earth`, `fire`) keep `support_units` `{}`. In the evaluation this profile only ever plays the Water seat (3.1).

**Step 2: `rts/data/ai/aggressive_s5_rxdd_tcw.json`** (`"id": "aggressive_s5_rxdd_tcw"`): everything of step 1, plus:

| Key | Value (Standard's) | Unit, range | Why |
| --- | --- | --- | --- |
| `use_casts` | `true` (false) | boolean | rule CW |
| `wave_aim_weights` | `{ "melee": 0, "all": 100 }` (`{ "melee": 100, "all": 0 }`) | weights 0 to 100, sum above 0 | count every armed ground or water enemy: the opponents' counter-mix answers Water with ranged units (P-013), which the melee aim ignores. No draw (2.2). Placeholder; question Q-2 |
| `wave_min_enemy_supply` | `4` (unchanged) | supply, 0.5 to 200 | the **valid group** threshold (2.4); two Pummelers; placeholder |
| `wave_max_commands_per_think` | `4` (unchanged) | commands, 0 to 40 | the command limit (2.4) |
| `wave_melee_range_tiles` | `1` (unchanged) | tiles, 0.5 to 3 | not read with the all aim |

`grounding_min_air_supply` and `grounding_max_commands_per_think` stay as in Standard. Water has no grounding unit, so rule CG emits nothing for the Water seat.

### 2.4 Definitions (step 2), all in view terms and profile numbers

- **Valid group:** the visible enemy units in one wave strip of a ready own caster that are army units (`IsArmy`), not on the air layer and armed (`Definition.Weapon != null`), whose supply sums to at least `wave_min_enemy_supply` (supply, 0.5 to 200; candidate 4, placeholder). "Visible" means listed in `AiWorldView.VisibleEnemies` this think. A unit under fog or above the caster's eye height (vision's high-ground rule) is not counted.
- **Empty lane:** a strip whose valid-group score is below `wave_min_enemy_supply`. Rule CW never casts into it. The harness separately counts any cast whose strip held **no** enemy army unit at all at cast time (3.2) as an "empty-lane cast". That count must be 0.
- **Cooldown:** a caster is ready when `WaveReadyTick <= tick + CommandDelayTicks` (existing `AbilityReady`). With the harness delay of 0 and the online delay of 3 ticks below the 10-tick think interval, no second cast can be sent before the first is applied.
- **Command limit:** at most `wave_max_commands_per_think` casts per think, casters in ascending entity ID order. Each cast also counts against the global `max_commands_per_think` through `Emit`. A refused `Emit` ends nothing else.
- **Tie-breaks (existing, unchanged):** casters in ascending ID; directions in `TerrainGrid.NeighbourDx/Dy` order, ties to the lower index; enemies in ascending ID.

So step 2 is **"switch on `use_casts` in a candidate profile"** plus the draw fix 2.2. No new casting code.

### 2.5 Determinism

No floating point, no new random draw, no new collection iteration. The two changed branches read only profile booleans. Step 1 adds no random draw. Step 2 removes one draw that a fixed aim does not need. Every list involved is already walked in ascending ID or ordinal order. Since 2.1 and 2.2 change `rts/src/Ai`, the `sim-reviewer` reviews them before merge, as `CLAUDE.md` requires.

## 3. Harness changes (`rts/tools/BalanceHarness`)

### 3.1 Water-only test seat: `--candidate-faction <faction id>`

- **Allowed** only with `--behaviour` (which always uses the paired layout), and only together with `--paired-faction` naming the same faction. Anything else is an error naming `--candidate-faction`, as is an unknown faction (copy the `--paired-faction` checks in `BatchOptions.cs` and `BehaviourRunner.cs`).
- **Seat rule.** A new overload in `GameRunner`: `PairedProfileInSlot(int game, int slot, string profileA, string profileB, string factionInSlot, string candidateFaction)`. It returns profile B only when `slot == game % 2` **and** `factionInSlot == candidateFaction`, else profile A. With an empty `candidateFaction` it behaves exactly as the existing overload.
- **Effects.** In a cross cell such as `skai_vs_water`, one game of each pair is Standard against Standard (the candidate's layout slot plays Skai, so it gets A), and the other has the candidate on Water against a Standard Skai. Both games share the pair's seed and seats, so the pair compares Standard-Water with candidate-Water against an identical opponent. In `water_vs_water` the layout is unchanged: the candidate plays one Water seat against a Standard Water seat. Factions still swap on odd pairs, so the Water seat plays slot 0 in half the pairs and slot 1 in the other half: **both starting positions**.
- **Plumbing.** `GameRunner.PlayLadder` gets an optional parameter `string candidateFaction = ""` and passes `FactionInSlot(matchup, pair, slot)` to the overload. `BehaviourRunner` adds `--candidate-faction <id>` to the worker argument list only when the flag is given. The worker (`BatchRunner`), the spot check and `--trace --paired` pass it through, so a single game can be replayed. Records keep `candidate_slot = game % 2` (the layout slot); `profile_slot0`/`profile_slot1` name the profiles that actually played. When the flag is given, the record gains `"candidate_faction":"<id>"` after `candidate_slot`. Without it, no byte changes. The `--paired-faction` filter then gives the right slot-games: the demoted slot is never the candidate's slot-game of that faction.
- `README.md` of the harness: one paragraph under "Faction-paired test".

### 3.2 Wave observer: `--wave-observe`

- **Allowed** only with `--behaviour` (error otherwise). Passed to workers. With the flag off, every record, line and exit code stays byte for byte as it is today.
- **New file** `WaveMetricsCollector.cs`. It is read-only, like `ProductionMetricsCollector`: `SummaryObserver` creates it when the flag is on and feeds it every step's events and the simulation after each step. It never submits a command and never steps the simulation. It appends one member `"wave"` to each slot summary (`GameSummary`, written after the existing members; old records without it parse as absent).
- **Settings** (`rts/data/scripts/ai_eval/ai_eval.json`, read by `AiEvalSettings`; each value with a comment line in the standard format):

| Key | Meaning | Unit | Range | Start value |
| --- | --- | --- | --- | --- |
| `wave_valid_min_supply` | least visible enemy army supply in a strip for an opportunity or a valid cast | supply | 0.5 to 200 | 4 (placeholder; equal to the candidate's `wave_min_enemy_supply`, kept separate so the measure does not move with the profile) |
| `wave_contest_radius_tiles` | radius around a caster in which an enemy and an own armed army unit make the second "contested" | tiles | 1 to 40 | 8 (placeholder) |
| `wave_survival_seconds` | how long after a cast the caster must live, and the window of the per-cast trade | seconds | 1 to 60 | 10 (the plan's "ten-second survival") |
| `wave_trade_window_seconds` | end of the window for army value lost (trades) | seconds | 60 to 2400 | 600 (placeholder) |

- **Definitions** (all integer or `Fix64`; the JSON output is integers):
  - *Army unit*: definition with `Economy.FootprintTiles == 0`, `Hq == null`, not `Economy.CanGather`, speed above 0. *Armed* adds `Weapon != null`. *Army value* of a unit is `CostCommon + CostRare`.
  - *Caster*: a live, complete unit of the slot whose definition has `Flood.CanCastWave`.
  - *Own water*: the tile under a unit `IsFlooded` with `WaterTeam` equal to the unit's team, read as in `rts/docs/reports/water_strength/floodobs_Program.cs.txt`.
  - **Per-step cache.** At the end of each step, for every live unit, store its tile index, own-water flag, owner, army and armed flags, layer and supply. While any caster is alive, also store each team's visible enemy set (`sim.Vision.CollectVisibleEnemies`). A `WaveCastEvent` of step t is judged against the cache of the end of step t-1. Commands apply in step 2, before movement, so that cache is the state the simulation cast in.
  - **Per cast** (one row per `WaveCastEvent` of the slot, in event order): `[tick, wet, strip_supply, strip_visible_supply, pushed_supply, survived, own_lost, enemy_lost]`.
    - `wet`: 1 if the caster's cached tile is own water, else 0.
    - `strip_supply`: the cached supply of enemy armed non-air army units on the strip tiles. The strip is `AiAbilities.WaveTiles(caster tile x, y, DirX, DirY, wave length, wave width, map width, map height)`.
    - `strip_visible_supply`: the same, counting only units in the caster team's cached visible set.
    - `pushed_supply`: the supply of enemy army units named by `UnitPushedEvent`s of the same step.
    - `survived`: 1 if the caster is alive at cast tick plus `wave_survival_seconds`; 0 if it died before; -1 if the game ended first.
    - `own_lost` and `enemy_lost`: the army value each side lost from the cast tick (exclusive) to cast tick plus `wave_survival_seconds` (inclusive), or to the game's end.
  - `rejected_casts`: `CommandRejectedEvent`s whose `Command` is a `CastWaveCommand` issued by the slot's player.
  - **Per-second samples** (ticks that are multiples of the tick rate), for each slot that has a caster:
    - Build `AiWorldView.Build(sim, player)`. For each caster whose `WaveReadyTick <= tick`, take `AiAbilities.ChooseWave(view, caster, false, Fix64.One, out _)`.
    - The second is an **opportunity** when any caster's score is at least `wave_valid_min_supply`. Count `opportunity_seconds`, and `opportunity_seconds_wet` when that caster stands on own water (the lowest-ID qualifying caster decides).
    - An **episode** is a maximal run of consecutive opportunity seconds. It is converted when the slot has a `WaveCastEvent` from the episode's first sample tick up to its last sample tick plus one second. Count `opportunity_episodes` and `episodes_with_cast`.
    - `caster_alive_seconds` counts the seconds with at least one caster. `contested_seconds` counts the seconds in which some caster has, within `wave_contest_radius_tiles`, both a visible enemy armed army unit (from the view) and an own armed army unit.
  - **Flooded damage:** for each `UnitDamagedEvent` whose attacker is an armed army unit of the slot, add the damage to `damage_own_water` or `damage_dry` by the attacker's cached own-water flag. Likewise `damage_taken_own_water` and `damage_taken_dry` for the slot's armed army units as targets of an enemy. Sum in `Fix64` and write `FloorToInt`.
  - **Trades:** `army_value_lost` is the army value of the slot's army units killed (`UnitKilledEvent`, victim owner the slot) over the game. `army_value_lost_window` is the same up to `wave_trade_window_seconds`. Workers and structures are not counted.
- **JSON shape** (`"wave":{...}`, keys in this order): `opportunity_seconds`, `opportunity_seconds_wet`, `opportunity_episodes`, `episodes_with_cast`, `caster_alive_seconds`, `contested_seconds`, `casts` (array of the 8-integer rows), `rejected_casts`, `damage_own_water`, `damage_dry`, `damage_taken_own_water`, `damage_taken_dry`, `army_value_lost`, `army_value_lost_window`.
- Training counts and the first Tidecaller tick come from the existing `trained` and `first_tick` members. Economy comes from the existing `income` buckets and the `income_by` check; wins from `won`. Nothing is duplicated.

### 3.3 What the evaluation needs, and where it comes from

| Measure | Source |
| --- | --- |
| Tidecaller trained, first tick | existing `trained`, `first_tick` |
| Reached a contested fight | new `contested_seconds` |
| Opportunities, conversion | new `opportunity_*`, `episodes_with_cast` |
| Casts, valid group, empty lane, hidden target, wet or dry | new `casts` rows |
| Rejected casts | new `rejected_casts` (today only `--trace` prints rejections) |
| Ten-second survival | new `casts[...].survived` |
| Flooded damage | new `damage_*` |
| Trades | new `army_value_lost_window` of both slots |
| Economy | existing `income_by` check (300 s), `income` buckets, `army_supply_ratio_at` (300 s) |
| Wins | existing `won` check with `--paired-faction water` |

## 4. Tests

Builder: put the AI tests in `rts/tests/Sim.Tests/Ai/AiMechanicTests.cs` (new region "Water ability path, ai_water_wave.md", reusing `Greybox`, `SupportBase`, `SupportWaterScene`, `Spawn`, `Decide`, `Apply`, `Trains`, `Of`, `Key`, `MemoryWithAim`). Put the whole-game tests in `AiProductionTests.cs` (reusing `Trace`, `ProfileText`, `PinnedS5Hash`). Put the harness tests in a new `rts/tests/Sim.Tests/Harness/WaterWaveHarnessTests.cs`. `TC` is `aggressive_s5_rxdd_tc` and `TCW` is `aggressive_s5_rxdd_tcw`, both loaded from the data set.

Existing tests that list profiles must learn the two new IDs. Grep `rts/tests` for `aggressive_s5_rxds` and add both IDs wherever it is listed (`CarryingProfiles` arrays, the ID lists in `AiOpeningTests`, `AiVarietyTests`, `AiFightTests`, `AiKiteCorrectionTests`, `AiAirFloorTests`, `AiEarthAbilityTests`). In `AiMechanicTests.Profiles_SwitchAndValues`, `UseCasts` is true for `_m`, `_pd` and `TCW`, and `TCW`'s aim weights are 0 and 100. In `Profiles_SupportSwitchAndValidation`, `UseSupportUnits` is true also for `TC` and `TCW`, `SupportMaxPerType` is 1 for them and 3 elsewhere, and their water plan has one support unit. No existing assertion may be weakened otherwise.

| # | Name | Scenario | Asserted |
| --- | --- | --- | --- |
| WW-1 | `Ww1_KeyOffIsStandard` (`AiProductionTests`) | (a) `aggressive_s5` text with `"support_skip_unaffordable": false` inserted after `"use_static_defence": true,`, both seats; (b) Skai `aggressive_s5_rxdd`, Water the rxdd text with the key written false; (c) every shipped profile except `TC` and `TCW` | (a) `Trace` ends with `"|hash " + PinnedS5Hash`; (b) `Trace` equals `Trace(rxdd, rxdd)`; (c) `SupportSkipUnaffordable` is false |
| WW-2 | `Ww2_CandidatesAreRxddPlusTheirKeys` | read `rxdd`, `TC`, `TCW` files; drop every line whose trimmed text starts with `//`, the `"id"` lines and rxdd's `"skirmish_difficulty"` line | the remaining lines of `TC` differ from rxdd's exactly in the five lines of 2.3 step 1, and `TCW` from `TC` exactly in the `use_casts` and `wave_aim_weights` lines (assert the exact line sets) |
| WW-3 | `Ww3_OneTidecallerWhenAffordable` | `SupportWaterScene(out sim, 6)` (12 army supply), `TC`, memory `new AiMemory { AttackThreshold = 8 }` with `EnemyTypes["water.grasper"] = new EnemyTypeEstimate { Count = Fix64.One, LastSeenTick = sim.Clock.Tick }` (a sighted water-layer type meets the need, as in `AiMechanicTests` line 1288) | one `Train(tidepool, water.tidecaller)` before any composition `Train`; with 1 own Tidecaller and 54 Grasper supply (`SupportWaterScene(out s, 27, 1)`), no Tidecaller `Train` (max 1) |
| WW-4 | `Ww4_NeedUnmetNoTidecaller` | WW-3's scene with `EnemyTypes` empty, and with only `skai.roc_rider` (air) in it | no Tidecaller `Train`; the intents equal those of `TC` with water `support_units` `{}` (`Key` equality) |
| WW-5 | `Ww5_RareShortFallsBack` | WW-3's scene with `SetStock(5000, 24)` (rare 1 below the cost); then the same with one `water.tender` gathering at the nearest greybox field (gather command submitted, stepped until it is not idle) so rule R's income test holds | key on (`TC`): no Tidecaller `Train`, at least one composition `Train`, and the intents equal `TC` with `support_units` `{}`; key written false, with the gathering worker: no `Train` intent at all (the stall the key removes) |
| WW-6 | `Ww6_CommonShortFallsBack` | WW-3's scene with `SetStock(99, 400)` | as WW-5 key on (intents equal `TC` with `support_units` `{}`) |
| WW-7 | `Ww7_ProductionResumesWhenBlocked` | WW-3's scene; (a) both Tidepools busy (`TrainUnitCommand` of a Grasper in each, stepped once) and a complete idle `water.shell_forge` spawned; (b) then WW-5's rare-short state, then `SetStock(5000, 400)` | (a) no Tidecaller `Train`, a composition `Train` at the Shell Forge; (b) first think: no Tidecaller; second think after the stock change: `Train(_, water.tidecaller)` |
| WW-8 | `Ww8_CasterDeathRetrains` | WW-3's scene with 1 own Tidecaller (12 supply of Graspers besides); remove the Tidecaller with a script `RemoveUnitCommand`, step once | before: no Tidecaller `Train`; after: one |
| WW-9 | `Ww9_EscortTrails` | `M2_7_Trail`'s scene with `TC` | the same `Move(tidecaller, expected)`, no `AttackMove` for it |
| WW-10 | `Ww10_ValidGroupCasts` | `WaveScene()` of M2-2 with `TCW` and `new AiMemory { AttackThreshold = 8, Variety = AiVariety.Create(TCW, TCW.RequireFaction("water"), 1, 20) }` (no test hook: the aim must come from the profile) | aim is `All`; one `CastWave(caster, (22.5, 17.5))`; applied: `WaveCastEvent` direction (1, 0), all three Pummelers pushed; `M2_3_AimAll`'s scene with `TCW`: one cast at (18.5, 21.5) |
| WW-11 | `Ww11_EmptyLaneNoCast` | Tidecaller at (18.5, 17.5) with `TCW`; (a) 3 Pummelers at (26.5, 17.5) to (28.5, 17.5) (outside every strip: more than 6 tiles along); (b) 1 Pummeler at (21.5, 17.5) (supply 2, below 4); (c) 2 Pummelers at (21.5, 17.5), (22.5, 17.5) (supply 4) | (a) and (b): no `CastWave`; (c) one `CastWave` (the bound is "at least") |
| WW-12 | `Ww12_HiddenUnitsNoCast` | `prototype_1v1`; the test searches the map in row-major order for the first tile L (walkable for water and ground units, not a ramp) and an axis direction where the tiles at 2, 3 and 4 steps are walkable non-ramp tiles of greater height; Tidecaller on L, 3 Pummelers on those tiles, `TCW` | guard: the Pummelers are not in `AiWorldView.Build(sim, P0).VisibleEnemies` (fail the test with a message if the search finds no such tiles); no `CastWave`; after spawning an own `water.reef_runner` beside the Pummelers on the high ground and stepping once, they are visible and one `CastWave` is emitted |
| WW-13 | `Ww13_CooldownAndNoReject` | WW-10's scene; cast applied at tick T; respawn 3 Pummelers in the east strip at T+300 and T+590 | thinks at T+10, T+300 and T+590 emit no cast; the view's `WaveReadyTick` is T+600; at T+600 one cast, and stepping it gives no `CommandRejectedEvent` |
| WW-14 | `Ww14_CommandLimit` | `TCW` text with `"wave_max_commands_per_think": 4` replaced by `2`; three Tidecallers at (18.5, 12.5), (18.5, 17.5), (18.5, 22.5), each with 2 Pummelers east of it (x 21.5 and 22.5, same row) | exactly 2 `CastWave`, for the two lowest caster IDs |
| WW-15 | `Ww15_FixedAimDrawsNothing` (`AiVarietyTests` or `AiMechanicTests`) | `AiVariety.Create` for `TC` and `TCW`, water plan, seeds 1 to 50, then 5 calls of `DrawAttackAdvantageOffset` each | per seed: same opening, same `MainPlan` and `OpeningPlan` compositions, same `ExpandOffsetSeconds`, same 5 offsets; `TCW.WaveAim` is `All`, `TC.WaveAim` is `Melee` (default); `V1_DrawReproducibility`, `V2_Distribution` and `V2_WallDistribution` pass unchanged |
| WW-16 | `Ww16_CandidateGamesTwice` (`AiProductionTests`) | `Trace(rxdd, TC)` and `Trace(rxdd, TCW)` (Skai Standard, Water candidate), each twice | identical texts each time |
| H-1 | `CandidateFaction_SeatRule` | the new `PairedProfileInSlot` overload with A = "a", B = "b", faction `water`; `skai_vs_water` games 0 to 3; `water_vs_water` games 0 and 1 | `skai_vs_water`: g0 a/a, g1 a/b, g2 b/a, g3 a/a (slot0/slot1); `water_vs_water`: g0 b/a, g1 a/b; empty faction equals the old overload for all 8 cases |
| H-2 | `CandidateFaction_Errors` | option parsing | error naming `--candidate-faction` without `--behaviour`, without `--paired-faction`, with a different `--paired-faction`, with an unknown faction |
| H-3 | `CandidateFaction_RecordsAndPlay` | `PlayLadder` of `skai_vs_water` games 0 and 1, `--max-game-seconds 30`, A = `aggressive_s5_rxdd`, B = `aggressive_s5_rxdd_tcw`, faction `water` | game 0's record has `profile_slot0` and `profile_slot1` both rxdd, the same `state_hash` as game 0 played with B = A, and `"candidate_faction":"water"`; game 1 has `profile_slot1` = tcw |
| H-4 | `WaveObserve_OffUnchanged` | one paired `skai_vs_water` game of 30 s with and without the wave collector | the records are equal once the `wave` members are removed; equal `state_hash` and `play_signature` |
| H-5 | `WaveObserver_CastRow` | greybox, M2-2's scene, collector attached, the cast applied, then 200 steps | one cast row `[T, 0, 6, 6, 6, 1, 0, 0]`; a second scene where the caster is removed at T+100: `survived` 0; a third where observation stops at T+100: `survived` -1 |
| H-6 | `WaveObserver_Opportunity` | Tidecaller ready, 2 Pummelers in the east strip for 3 sampled seconds, then the cast; separately 1 Pummeler only | `opportunity_seconds` 3, `opportunity_episodes` 1, `episodes_with_cast` 1; with 1 Pummeler all three 0 |
| H-7 | `WaveObserver_RejectedCast` | a `CastWaveCommand` submitted for a caster on cooldown | `rejected_casts` 1 |
| H-8 | `WaveObserver_FloodedDamageAndTrades` | own Tidepool stepped until a neighbouring tile is own water (assert it); an own Grasper on that tile and an enemy Grasper on an adjacent dry tile fight until one dies; separately an own `water.tender` is killed | the own Grasper's hits are in its slot's `damage_own_water` (its `damage_dry` 0) and in the enemy slot's `damage_taken_dry`; the enemy's hits are in the enemy slot's `damage_dry` and the own slot's `damage_taken_own_water`; the dead Grasper's `CostCommon + CostRare` is in its owner's `army_value_lost` and `army_value_lost_window`; the killed Tender adds 0 |

The whole suite must pass on the branch, every existing pin unchanged.

## 5. Evaluation (predeclared; fixed before the first game)

The builder writes `rts/docs/reports/skirmish_cpu/water_wave/PREDECLARED.md` (a copy of this section with the chosen base seed and the seed check output filled in) and commits and pushes it **before the first evaluation game**. It is never edited afterwards. Nothing listed here (arms, cells, game counts, thresholds, settings values, profile values, seeds) changes after a game has run. If a defect (crash, determinism break, rejected cast caused by a code fault) is found, it is fixed, the fix is reported, and everything is re-run from the start on the same seeds. A failed candidate stays hidden. Nothing is loosened without the developer's decision.

### 5.1 Arms, seats, cells

- **Arms:** Standard (`aggressive_s5_rxdd`), step 1 (`aggressive_s5_rxdd_tc`), step 2 (`aggressive_s5_rxdd_tcw`).
- **Water-only test seat:** the candidate profile plays only the Water seat. The opponent seat always plays `aggressive_s5_rxdd` (3.1). In the Water mirror, the candidate's Water seat plays a Standard Water seat.
- **Map:** `prototype_1v1` only. **Cells:** `skai_vs_water`, `fire_vs_water`, `earth_vs_water`, `water_vs_water`. Each pair swaps factions on odd pairs, so the Water seat starts from both positions equally.
- **Dry and water-rich conditions:** the map has no water of its own (P-013), so the two conditions are recorded per cast and per opportunity second through the `wet` flag (caster on own water or not). All arms play the same data, so the terrain and flood rules are identical across arms.

### 5.2 Runs and size

| Run | `--profile-a` | `--profile-b` | Games per cell | Pairs per cell (per start position) |
| --- | --- | --- | --- | --- |
| R1 | `aggressive_s5_rxdd` | `aggressive_s5_rxdd_tc` | 48 | 24 (12) |
| R2 | `aggressive_s5_rxdd` | `aggressive_s5_rxdd_tcw` | 48 | 24 (12) |

Total: 384 games plus the spot check's 2 per run. **Size from earlier runs:** 72-game cells at `--jobs 4` took 2380 s for 144 Skai-Water games (`ai_water_fixes`, about 66 core-seconds per game), 1365 s for 48 Water mirrors (about 114), and 2278 s for 72 Earth-Water games (`ai_abilities_am`, about 127); Fire-Water is assumed to be about 70. That gives 48 x (66 + 70 + 127 + 114), about 18,100 core-seconds per run, about 9,050 s at `--jobs 2`, or about 10,000 s with 10 percent for the observer. **Both runs take about 5.5 hours.** The run is not cut short if it is slower; the wall time is reported.

The step 2 against step 1 comparison is made offline. In R1 and R2 the candidate's Water slot-game of pair p of a cell has the same seed, slot, opponent and opponent profile, so the two are matched by (matchup, game). The Standard-against-Standard games of the cross cells are played in both runs and must be byte-identical (check I-2).

### 5.3 Commands (repository root, after `dotnet build rts/RtsGame.sln -c Release`; harness copy outside the checkout as in `safe_build`)

```
RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=<scratch>/cache_R1 dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- --data rts/data --behaviour --profile-a aggressive_s5_rxdd --profile-b aggressive_s5_rxdd_tc --candidate-faction water --paired-faction water --wave-observe --checks won,income_by,army_supply_ratio_at,worker_losses_pre_overrun --games 48 --maps prototype_1v1 --matchups skai_vs_water,fire_vs_water,earth_vs_water,water_vs_water --seed <B> --max-game-seconds 2400 --jobs 2 --out <scratch>/R1
```

R2: the same with `--profile-b aggressive_s5_rxdd_tcw`, `cache_R2` and `<scratch>/R2`. Analysis: `python3 -I rts/docs/reports/skirmish_cpu/water_wave/wave_eval.py <scratch>/R1/behaviour.jsonl <scratch>/R2/behaviour.jsonl > wave_eval_out.txt`. The builder writes and commits this script. It reproduces the harness's `BEHAVIOUR_PAIRED` lines for `won`, `income_by` and `army_supply_ratio_at` exactly, as a check of itself, and uses the exact two-sided sign test (`math.comb`, ties left out, alpha 0.05).

### 5.4 Seeds

The builder picks one fresh 13-digit base seed B before anything runs, and a second one B2 for confirmation. Freshness check: the checkers of earlier reports were kept in scratch folders, not committed. Their method is in `rts/docs/reports/skirmish_cpu/raid_exposure/README.md` ("Seeds") and `rts/docs/reports/skirmish_cpu/safe_build/PREDECLARED.md` ("Seeds"). Rewrite it as `rts/docs/reports/skirmish_cpu/water_wave/seedcheck.py` and commit it:
- **Spent numbers:** every integer of 4 or more digits on any line mentioning "seed" under `rts/docs`, `rts/tools`, `rts/tests` and `rts/data/scripts/ai_eval/ai_eval.json` of this tree, and of `origin/review/p013-water`, `origin/review/flood-rules-fix`, `origin/review/timing-ab` and `origin/review/art-v18` (`git grep` on the fetched refs). Add 20261128, 20261219 and 20261223 (never to use).
- **Spent seeds:** each spent number used as a base for games 0 to 71 of every `<a>_vs_<b>` of the four factions on `prototype_1v1` and `greybox_1v1`, of the raid script stems, and as a literal seed.
- **Check:** none of B's derived seeds may be among them. The derived seeds are `GameSeed(B, "prototype_1v1", cell, p)` for p 0 to 23 of the four cells, and the same for B2. B and B2 must not be spent numbers themselves.
- Implement `GameSeed` as `SeedDerivation.cs` does (FNV-1a 64 of `map + "/" + matchup`, xor base and index, SplitMix64 finaliser, all mod 2^64). **Verify** that it reproduces `8831828278328383155` for base 20261213, `prototype_1v1`, `skai_vs_water`, index 0 (`reports/ai_water_fixes/h2h/behaviour.jsonl`, game 0). Positive control: base 4829371650284 must be reported as colliding. Print the counts into `PREDECLARED.md`.

### 5.5 Integrity checks (any failure: INVALID; fix, report, re-run all on the same seeds)

- **I-1** Both runs exit without a spot-check failure (exit code not 3), with 192 records each and no error line.
- **I-2** For every cross-cell pair, the Standard-against-Standard game has the same `state_hash` and `play_signature` in R1 and R2.
- **I-3** In every Standard Water slot-game: no Tidecaller trained, `casts` empty, `rejected_casts` 0.
- **I-4** Every R1 candidate slot-game has `casts` empty (step 1 casts nothing).

### 5.6 Decision rule

Notation:
- **C** = candidate Water slot-games and **S** = Standard Water slot-games of a run, as `--paired-faction water` selects them.
- **Not worse** = the exact two-sided sign test over pairs (ties out) is not significant at 0.05 with the candidate behind (a `BEHAVIOUR_PAIRED` verdict other than `WORSE`; the same rule offline).
- **Margin** of a slot-game = the opponent slot's `army_value_lost_window` minus its own.
- **Trade ratio** of a set of slot-games = the sum of opponent `army_value_lost_window` over the sum of own. All pooled over the four cells unless a cell is named.

**Step 1 passes** when all of these hold (R1):
- **T-1 Caster trained:** at least 80 percent of the C slot-games whose game reached 300 s train at least one Tidecaller (placeholder).
- **T-2 Reaches a fight:** at least 60 percent of the C slot-games that trained a Tidecaller have `contested_seconds` at least 1 (placeholder).
- **T-3 Production not held:** `income_by` (300 s) and `army_supply_ratio_at` (300 s) are not worse; and the median of C's common plus rare deposited by 600 s (from `income` buckets; games ended earlier count their total) is at least 0.95 of S's median (placeholder).
- **T-4 Trades:** the margin is not worse (C against S, paired).
- **T-5 Wins:** `won` is not worse.

**Step 2 passes** when all of these hold (R2, and R2 against R1 matched by (matchup, game)):
- **W-1 Casts at fights:** at least one cast in at least 50 percent of the C slot-games with `contested_seconds` at least 1 (placeholder).
- **W-2 Valid targets:** every cast has `strip_visible_supply` at least `wave_valid_min_supply`, no cast has `strip_supply` 0 (empty lane), and `rejected_casts` is 0 in every C slot-game. Reported separately for wet and dry casts. Both splits must hold.
- **W-3 No more casting with worse trades (the plan's rejection rule):** against step 1 on matched slot-games, the margin is not worse **and** step 2's trade ratio is at least 0.95 of step 1's (placeholder). Step 2 casts more than step 1 by construction, so failing either half rejects step 2.
- **W-4 Trades against Standard:** the margin is not worse.
- **W-5 Wins:** `won` is not worse against Standard, and not worse against step 1 on matched slot-games.
- **W-6 Economy:** T-3 holds for R2.

**Verdicts.**
- Each step is PASS or FAIL. A FAIL names the failed items.
- A PASS means only "confirm": run the same command(s) on B2. For step 1 that is R1. For step 2 it is R1 and R2, since W-3 needs both. That is about 2.8 or 5.5 hours, scheduled separately. A step is **confirmed** only if every one of its items passes again on B2.
- Neither verdict promotes anything. The developer decides, and every result needs a re-measure after P-013 and the flood-rule change land.

**Reported, not judged** (each per arm, per cell and pooled):
- Opportunity seconds (wet and dry) and episodes, and conversion (`episodes_with_cast / opportunity_episodes`).
- Casts per C slot-game; wet share of casts; strip and pushed supply.
- Ten-second survival rate (`survived` 1 over judged casts), wet and dry.
- Per-cast ten-second swing (`enemy_lost - own_lost`).
- Flooded damage share (`damage_own_water / (own + dry)`) dealt and taken.
- Tidecallers per game and the first Tidecaller time.
- Wins per cell with Wilson intervals, and the minimum detectable effect printed by the harness.
- Game length; worker losses before overrun.
- Every regression seen, whether or not it is in the rule.

### 5.7 Report

`rts/docs/reports/skirmish_cpu/water_wave/README.md`, following plan section 6: commit, profiles, data commit, B (and B2), derived-seed check, commands, wall times, every item of 5.5 and 5.6 with its numbers, reported measures, failed cases, unrun tests, rollback ("delete the two profile files; the key and the draw fix change no shipped profile's play"). Commit `wave_eval.py`, `wave_eval_out.txt`, `seedcheck.py`, and one CSV of per-pair rows. The raw `behaviour.jsonl` files stay in scratch unless they are under 5 MB.

## 6. Build order

1. 2.1 and 2.2 with WW-1, WW-3 to WW-15. Then the profiles of 2.3, WW-2, WW-16 and the profile-list test updates. Full suite.
2. 3.1 and 3.2 with H-1 to H-8, the harness README, and the `ai_eval.json` keys. Full suite.
3. `sim-reviewer` pass on the `rts/src/Ai` diff.
4. Seeds and `PREDECLARED.md`, committed and pushed. Then R1 and R2 at `--jobs 2`, the analysis, and the report.

Changelog bullets go to the coordinator in the builder's report.

## 7. Questions for the developer

- **Q-1 (escort outside an attack).** Rule ST sends the Tidecaller to the rally point in every stance but Attack. When the army leaves to defend a raided base, the Tidecaller stays behind. *Recommended default:* keep ST unchanged for this experiment and read T-2 (`contested_seconds`). If defence fights are missed, a later step can trail the defending group.
- **Q-2 (aim).** Developer decision Q-6 of `ai_mechanic_use.md` drew the aim per match (melee or all) for `aggressive_s5_m`. This spec uses a fixed all aim in the candidate, because Water's opponents answer it with ranged units and the draw would move the attack-jitter stream. *Recommended default:* fixed all aim (`{ "melee": 0, "all": 100 }`). A melee-aim arm can be measured later as its own candidate.
- **Q-3 (a water-rich map).** "Water-rich conditions" are measured here as casts made from own flood on `prototype_1v1` (the coordinator fixed the map). A map with its own water would test them directly. *Recommended default:* `prototype_1v1` only now. A water map belongs with the separate map/rules comparison the plan keeps for downhill flood.
