<!-- rts/docs/specs/ai_earth_abilities.md -->
<!-- Build spec (revision 1, 3 Dec 2026): the skirmish AI uses every active Earth ability (Raise Ground, Recasting at the Shaping Structure, the Gravity Spire's grounding) and trains the units and builds the structures those abilities need, through one generic ability-use path driven by per-faction plan data (rule AB) that Fire's Burnout can join by adding data and one decision rule. No rts/src/Sim change; AI profiles are outside the content digest; Skai-versus-Water and aggressive_s3 pins stay. Build packages A1 to A5 and the measurement package A-M, numbered acceptance tests, open questions with the defaults the build runs on. Part of rts/docs/specs (index: README.md); built by Sonnet builders, each package reviewed by the sim-reviewer. -->
# Spec: the skirmish AI uses Earth's abilities

**Revision 1, 3 Dec 2026**, written by the designer against `main` at `245cd42`. Read for it: `CLAUDE.md`, `docs/STATUS.md`, `specs/earth_faction.md` (r2.1), `specs/ai_mechanic_use.md`, `specs/ai_threat_map.md`, `specs/ai_production_defence.md`, `specs/fire_faction.md` (r1), `reports/earth_first/README.md`, `reports/earth_e4/README.md`; code: `src/Ai/AiAbilities.cs`, `AiBrain.cs` (header, `Decide`, `Produce`, `TrainSupport`, `ResearchForMix`, `Army`, `CastGrounding`, `AbilityReady`), `AiIntent.cs`, `AiWorldView.cs`, `AiCounter.cs`, `AiProfile.cs` (plan parser), `data/ai/aggressive_s5.json`, `src/Sim/Factions/Earth/TailoringMechanic.cs`, `RaiseGroundCommand.cs`, `RecastUnitCommand.cs`, `Data/Tuning/EarthTuning.cs`, `tools/BalanceHarness/MechanicDetectors.cs`, the pin tests `Ai/AiEarthPlanTests.cs`, `Ai/AiVarietyTests.cs`, `Ai/FightSimTests.cs` and the candidate line-diff tests (`AiEconomyCalcTests.EC9_*` and its siblings).

**Why.** The first Earth measurement (`reports/earth_first/README.md`, seed 20261205) found that the Earth AI never issues `raise_ground` or `recast_unit`, never builds a Shaping Structure or a Siege Beast, never casts the Gravity Spire's grounding (`use_casts` is false in `aggressive_s5`), and lost 72 of 72 games to Skai with an air and worker-loss signature (about 19 Roc Riders per game against it, a median 32.5 Earth workers lost, army supply 24 against 62 at 450 s). On 3 Dec the developer asked for the AI to use all of Earth's and Fire's abilities, then a playable build to test. Fire's part is in `specs/fire_faction.md` (revision 2 in parallel); this spec defines the shared mechanism and Earth's rules.

**Standing developer decisions** that bind this spec: one strong AI (the rules go into `aggressive_s5` itself, not a side candidate); evaluated only on `prototype_1v1`; the AI must have a variety of tactics; no tuning toward results (every threshold below is fixed here before any measurement; one revision round at most, then the developer decides).

---

## 0. Ground rules

- **No `rts/src/Sim` change.** Every Sim read below is public and was checked: `TailoringMechanic.TryGetRaiseReadyTick(EntityId, out int)` (`TailoringMechanic.cs` 343), `sim.Tuning.Earth` (`EarthTuning`: `RaiseGroundUnits`, `RaiseRangeTiles`, `RaiseRadiusTiles`, `RaiseDurationTicks(clock)`, `RecastStationUnits`, `RecastRangeTiles`, `RecastingCostFraction`, `RecastPaysCostDifference`), `Unit.GroundingReadyTick` (already in the view), `sim.Mechanics.TryGetValue` (already used for flooding). Section 7 lists core changes: there are none. If a builder finds one unavoidable, stop and report to the coordinator.
- **Everything is a command.** The AI only emits intents that `AiCommandWriter` turns into commands submitted to the existing `ICommandSink` (`AiIntent.cs` 204-217). New commands for the AI: `raise_ground` (`RaiseGroundCommand(tick, issuer, sequence, caster, target)`), `recast_unit` (`RecastUnitCommand(tick, issuer, sequence, unit, station, into)`). `cast_grounding`, `move_unit`, `train_unit` and `build_structure` are already emitted. No new command or event type.
- **Fog.** The AI reads only `AiWorldView`: own units (now with their raise ready tick), visible enemies, public tuning, its enemy model and its memory. Nothing new about enemies.
- **The brain names no faction and no unit.** Unit IDs appear only in profile data and in `earth.json` (read through the view). Casters are found by `view.RaiseUnitIds` (from `earth.json raise_ground_units`) and `Definition.GroundingAbility`; stations by `view.RecastStationIds`. The plumbing exception of `ai_mechanic_use.md` (two files name Sim faction types: `AiWorldView.cs` and `AiIntent.cs`) grows by `Rts.Sim.Factions.Earth` in the same two files; say so in both headers.
- **Determinism (AI).** `Fix64` and integers only; own units, enemies and tiles walked in ascending entity ID or tile index; distances compared squared; every tie stated (default: lower entity ID, lower tile index, ordinal unit ID). **No new random draw**: rule AB draws nothing, and `AiVariety` gains no draw. AI memory is not hashed; determinism is shown by harness hashes and by same-input-same-intents tests.
- **Numbers.** No unit, combat, economy, map or tuning number changes. Every new AI decision number is a key in the faction plan's `abilities` object of `rts/data/ai/*.json`, with the house comment line `// <what it controls>. Unit: <unit>. Range: <range>. Source: rts/docs/specs/ai_earth_abilities.md <section>; placeholder.` Every value in this spec is a **placeholder** (the design doc gives none).
- **Profiles.** The `abilities` block goes into the `earth` plan of exactly the seven profiles that carry one: `aggressive_s5` and its candidates `aggressive_s5_e`, `_kite`, `_mid`, `_s`, `_fp2`, `_rr`, byte-identical in all seven (lesson of Earth E4: the candidate line-diff tests compare non-comment lines with `aggressive_s5`, so a block in one file only fails them). No other profile and no Skai or Water plan changes.

---

## 1. The shared mechanism: one ability-use path (rule AB)

### 1.1 In three parts

1. **Data:** a faction plan may carry an optional object `abilities`. Absent means this plan uses no ability rule and every existing rule runs exactly as today. Present, it holds `casters` (units the plan keeps a few of because they carry an ability; trained by rule SU's existing code) and one sub-object per decision rule, keyed by rule ID (`grounding`, `raise_ground`, `recast`).
2. **Decision:** one step, rule AB, runs in rule 6 (Army) after unit control and the profile casts, before wall breach, the support trail and the stance orders. It calls each present decision rule in ordinal order of its rule ID. Each rule reads the view, the plan entry and its own memory, emits intents through `Emit`, and may put units in `_controlled` (no stance orders this think).
3. **Plumbing:** three small tables, each one row per ability: the view's ready-tick reader (`AiWorldView.Build`), the intent kind and its command constructor (`AiIntent.ToCommand`). Nothing else in Rts.Ai knows the ability exists.

**Fire joins by data and one decision rule.** When `fire_faction.md` specifies Burnout, Fire adds a `burnout` sub-object to the `fire` plan's `abilities` (its keys documented there), one decision method plus its sub-object parser registered under rule ID `burnout`, and the plumbing rows its command needs (a ready-tick reader row if it has a cooldown, an intent kind, a constructor line). Casters, the order of rules, `_controlled`, the budget, the gating and the pin guarantee (1.4) are shared and unchanged. If Burnout is passive, Fire adds nothing here.

### 1.2 Data shape (faction plan, under `factions.<id>`)

```
"abilities": {
  "casters":      { "<unit id>": { "per_army_supply": 16, "max": 2, "needs": ["ground", "water"] } },
  "grounding":    { ... section 2 ... },
  "raise_ground": { ... section 3 ... },
  "recast":       { ... section 4 ... }
}
```

Every sub-object is optional; `abilities` must have at least one member. Parsing (`AiProfile.ParseFaction`, 1535): add `"abilities"` to the plan's `RejectUnknownKeys` list; parse it with `TryGetMember` (absent gives `null`); inside, `RejectUnknownKeys("casters", "grounding", "raise_ground", "recast")` and every sub-object rejects unknown keys and reads its keys with the `Require*` helpers and the ranges of the key tables. Errors name the file and key, as every profile error does.

Types (in `AiProfile.cs`, next to `AiFactionPlan`; illustrative):

```
public sealed class AiAbilityPlan      { Casters (SortedDictionary<string, AiCasterEntry>, ordinal), Grounding (AiGroundingUse?), RaiseGround (AiRaiseUse?), Recast (AiRecastUse?) }
public sealed class AiCasterEntry      { int PerArmySupply; int Max; IReadOnlyList<MovementLayer> Needs }
```

`AiFactionPlan` gains `AiAbilityPlan? Abilities` (constructor parameter with default `null`, so hand-built test plans compile unchanged). Every copy of a plan carries it: `AiFactionPlan.WithOrders` (`AiProfile.cs` 263-266, used by `AiVariety` 229-230 for openings and jitter) and the forced-opening copy (1507).

### 1.3 Casters key (`abilities.casters`)

| Key | Unit | Range | Value (placeholder) | Meaning |
| --- | --- | --- | --- | --- |
| `casters` | object: unit ID to entry | 0 to 8 entries; each key a mobile non-worker unit of the plan's faction with supply above 0 that some faction structure trains; no key also in `support_units` | `{ "earth.guardian": ... }` | Units kept for their ability, trained outside the army mix |
| `.per_army_supply` | army supply per caster | 1 to 200 | 16 | One caster per this much own army supply |
| `.max` | units | 0 to 10 | 2 | Most casters of this type wanted |
| `.needs` | list of layer names | 0 to 3 distinct of `ground`, `water`, `air` | `["ground", "water"]` | Wanted only once the enemy model holds an army type on one of these layers (empty: always). Raise Ground slows only ground and water units (`earth_faction.md` 2.4), so a Guardian is wanted only when the enemy fields such a unit. |

**Rule SU reuse (exact).** Today `Produce` calls `TrainSupport()` only when `use_support_units` (`AiBrain.cs` 3595), and `ResearchForMix` adds still-wanted support units to its list only then (2406). Change both to read one ordered list of **support entries** built once per think: the plan's `support_units` entries (only when `use_support_units`; max `support_max_per_type`, needs from `support_needs`) followed by the `abilities.casters` entries (always, when present; max and needs from the entry), merged in ordinal unit ID order. `SupportWanted` and `SupportNeedMet` take the entry's max and needs instead of reading the profile and plan directly. `TrainSupport()` runs when the list is non-empty. With `abilities` absent the list is exactly today's, so every existing profile plays as before. Rule ST (support trail) stays behind `use_support_units` and moves only unarmed units; casters are armed and fight with the army.

Consequences, stated so the builder does not "fix" them:
- **The counter-mix cannot remove a caster.** `use_counter_mix` (on in `aggressive_s5`; `counter_weight` 0.7 once `counter_full_confidence_supply` 8 is seen) replaces the plan composition (`AiBrain.cs` 1276), but rule SU trains casters before the deficit loop, as it trains support units today. A Guardian also scored by the mix is counted once (rule P counts own units of that type, so the casters reduce its deficit).
- **Research comes from rule RQ-1.** The Guardian needs `earth.guardian_plans`; RQ-1 already buys the first unmet research of every listed unit and builds the researcher (the Resonance Vault) when none exists (`AiBrain.cs` 2447-2454).

### 1.4 Where rule AB runs, and the pin guarantee

`Army()` (`AiBrain.cs` 4097) becomes, between `UnitControl(armyAll)` and the wall-breach call:

```
if (_profile.UseCasts) { CastGrounding(_profile.GroundingMinAirSupply, _profile.GroundingMaxCommandsPerThink); CastWave(); }
if (_plan.Abilities != null) { Abilities(armyAll); }   // rule AB, AiBrainAbilities.cs
```

`CastGrounding` gains the two parameters it reads from the profile today, so the `use_casts` path passes the same values and is bit-identical. `Abilities` runs, in ordinal order of rule ID, `grounding` (section 2), `raise_ground` (section 3), `recast` (section 4), each only when its sub-object is present. A future `burnout` sorts first.

**Why Skai-versus-Water and `aggressive_s3` cannot move.** (1) No Sim, tuning, map or unit file changes, and AI profiles are outside the content digest (E4 changed `aggressive_s5.json` and moved no pin), so every script hash stays. (2) Only `earth` plans carry `abilities`, and a controller reads only its own faction's plan; a Skai or Water controller sees `Abilities == null`, so: the support-entry list is today's list; rule AB is skipped; `CastGrounding` gets the profile values; the view's new fields are read-only copies (no draw, no mutation, no command); `AiVariety` draws exactly as before; the new memory fields are never touched. (3) `aggressive_s3` has no `earth` plan and is not edited. Every package re-runs the pin tests of A1-6.

**What moves:** every game with an Earth AI (no test pins one by hash today: `AiEarthPlanTests` checks only decided, rejection ratio and Forge Ring; the E4 report hashes `3551aa479a75c8fe` and `d6513da687b6a92a` are report values). Package A5 adds Earth regression pins.

### 1.5 View plumbing (`AiWorldView.cs`)

- `AiUnitView.RaiseReadyTick` (int, ticks, 0 upward): own units, the value of `TailoringMechanic.TryGetRaiseReadyTick` when found, else 0; enemy units 0. Filled in `Build` next to the wave ready tick (569-582): look the mechanic up once by `TailoringMechanic.MechanicId` (null when the match has none, then every value is 0). Constructor parameter with default 0, `Own(unit, waveReadyTick, raiseReadyTick)`.
- View-level, public tuning, copied once per `Build` from `sim.Tuning.Earth` and the clock (all read-only):

| Field | Type, unit | From |
| --- | --- | --- |
| `RaiseUnitIds` | `IReadOnlyList<string>`, unit IDs, ordinal | `RaiseGroundUnits` |
| `RaiseRangeTiles` | Fix64, tiles, 1 to 16 | `RaiseRangeTiles` |
| `RaiseRadiusTiles` | int, tiles (Chebyshev), 0 to 4 | `RaiseRadiusTiles` |
| `RaiseDurationTicks` | int, ticks, 1 upward | `RaiseDurationTicks(sim.Clock)` |
| `RecastStationIds` | `IReadOnlyList<string>`, unit IDs, ordinal | `RecastStationUnits` |
| `RecastRangeTiles` | Fix64, tiles edge to edge, 0.5 to 16 | `RecastRangeTiles` |
| `RecastCostFraction` | Fix64, fraction, 0 to 1 | `RecastingCostFraction` |
| `RecastPaysCostDifference` | bool | `RecastPaysCostDifference` |

The setters are `internal` (tests in `Sim.Tests` see internals, as for `WaveLengthTiles`).

### 1.6 Intent plumbing (`AiIntent.cs`)

- `AiIntentKind.RaiseGround = 12`: `AiIntent.RaiseGround(EntityId caster, FixVec2 target)`; `ToCommand` returns `new RaiseGroundCommand(tick, issuer, sequence, Unit, Point)`.
- `AiIntentKind.RecastUnit = 13`: `AiIntent.RecastUnit(EntityId unit, EntityId station, string into)` stored as `Unit`, `Target` (station) and `DefinitionId` (into); `ToCommand` returns `new RecastUnitCommand(tick, issuer, sequence, Unit, Target, DefinitionId)`.

The `Target` field's summary changes to "enemy unit for AttackUnit, own station for RecastUnit, else None".

### 1.7 Memory (`AiMemory.cs`, never hashed)

| Field | Type | Holds |
| --- | --- | --- |
| `OwnRaises` | `SortedDictionary<int, int>` | centre tile index of each own raise to its expiry tick (ticks); entries with expiry at or below the view tick are removed at the start of rule RG, ascending key |
| `RecastWalks` | `SortedDictionary<EntityId, AiRecastWalk>` | units walking to a station: `Station` (EntityId), `Into` (unit ID), `StartTick` (ticks) |
| `RecastActive` | bool | hysteresis state of rule RC (4.2) |
| `RecastLayer` | `MovementLayer` | the layer rule RC is covering while active |
| `LastRecastOrderTick` | int, ticks, -1 before the first | tick of the last walk started by rule RC |

### 1.8 New file

`rts/src/Ai/AiBrainAbilities.cs` (a part of the `Turn` partial class, as `AiBrainRaids.cs`): `Abilities`, rules RG and RC, the station step. The pure choosers `ChooseRaise` and the recast price go into `AiAbilities.cs` (stateless, as `ChooseGrounding`). The builder adds the `.meta` file for the new source file with a fresh GUID, as earlier AI packages did (for example `AiThreatMap.cs.meta` in `e071a52`). Header comments: `AiBrain.cs` gains a rule AB paragraph after the P1 paragraph (142-145); `AiAbilities.cs`, `AiWorldView.cs`, `AiIntent.cs`, `AiProfile.cs` and `AiMemory.cs` headers name this spec.

---

## 2. Gravity Spire grounding (`abilities.grounding`)

**Today.** Rule CG (`ai_mechanic_use.md` M1, `AiBrain.cs` 3926-3949) already casts from **every own unit with a ready grounding ability**, structures included (it skips one under construction), so it would cast from a Gravity Spire; but it runs only with the profile switch `use_casts`, which is false in `aggressive_s5` (turning it on would also turn on the Water wave, Skai's Downdraft and the wave-aim draw, and move the Skai-versus-Water pin). The Spire is already built: rule SD (`use_static_defence` true) built 2 to 3 per game in E4 and E-M (raid step: a drop-off raided `static_defence_after_raids` times within `raided_window_seconds` gets one, nearest the raiders, at most `static_defence_max_per_base` per base). So Earth needs only the cast.

**Rule (decision rule `grounding`).** When the plan has `abilities.grounding` and the profile's `use_casts` is false, rule AB calls `CastGrounding(min_air_supply, max_commands_per_think)` with the entry's values: each own unit with a ready grounding ability (`AbilityReady(GroundingReadyTick)`, not under construction), ascending ID, casts at the visible enemy flyer clump `AiAbilities.ChooseGrounding` picks when its score reaches `min_air_supply`. When `use_casts` is true the profile path has already run CG this think and the plan entry is ignored (CG runs at most once per think). No unit is taken into `_controlled`.

What it buys, by the rules already built: a grounded flyer's effective layer is Ground for 80 ticks (Spire cooldown 600 ticks; `earth_faction.md` E1-7), so Bruisers, Guardians and Quarriers (3 damage, targets G W) hit it, and Lancers hit it without the 0.75 air multiplier (`earth_faction.md` 2.7). Spires stand at raided drop-offs, so this is the AI's ability answer to air raids on the worker line.

| Key (`abilities.grounding`) | Unit | Range | Value (placeholder) |
| --- | --- | --- | --- |
| `min_air_supply` | supply of visible enemy flyers in the pulse | 1 to 200 | 3 (one Roc Rider) |
| `max_commands_per_think` | commands | 0 to 40 | 4 |

---

## 3. Raise Ground (`abilities.raise_ground`, rule RG)

### 3.1 What the rules allow (checked)

`RaiseGroundCommand.Apply` (`RaiseGroundCommand.cs` 39-79) and `TailoringMechanic.Raise` (268-305): the caster must be a live own unit whose ID is in `raise_ground_units` (`earth.guardian`), the target inside the world and within `raise_range_tiles` (6) of the caster's centre, and the caster's ready tick reached. Every Dry, unblocked, non-field tile within Chebyshev `raise_radius_tiles` (1, so 3 x 3) of the target's tile becomes Raised for 30 s with the caster's team; the 45 s cooldown starts even when nothing qualified. `SpeedMultiplier` (330-338) slows only ground and water units whose owner's team differs from the tile's team: **own and allied units are never slowed, and flyers never**. So no restriction on the AI's own army's path is needed: raising under its own advance costs only the cooldown. A raise also displaces flood water off the patch (W1), which helps against Water for free.

### 3.2 Rule

Runs inside rule AB when the plan has `abilities.raise_ground`. Notation: `R` = `view.RaiseRangeTiles`, `r` = `view.RaiseRadiusTiles`, `m` = `range_margin_tiles`.

1. Drop `OwnRaises` entries whose expiry is at or below `view.Tick` (ascending key).
2. **Casters:** own units, ascending ID, whose definition ID is in `view.RaiseUnitIds`, not under construction, with `AbilityReady(RaiseReadyTick)` (0 means never raised, so ready). Stop once `max_commands_per_think` raise intents were emitted this think.
3. **Counted enemies:** visible enemy units with `IsArmy`, `Layer` Ground or Water, a weapon, and not in `covered` (the enemies already inside a patch raised this think; empty at the start of the rule). An enemy whose tile is within Chebyshev `r` of the centre tile of any `OwnRaises` entry weighs 0 (it already stands on own raised ground).
4. **Weight** of a counted enemy f: `Fix64.FromInt(view.SupplyOf(f.Definition))`, times `home_weight` when f's position is within `home_radius_tiles` (squared distance) of the own HQ or of any own complete drop-off structure (`Economy.IsDropOff`), else times 1.
5. **Candidates** for caster g: every counted enemy c, ascending ID, whose tile centre `p_c = view.CentreOf(c.TileX, c.TileY)` satisfies `|p_c - g.Position|^2 <= (R - m)^2`. Score of c: the sum of the weights of counted enemies f with `max(|f.TileX - c.TileX|, |f.TileY - c.TileY|) <= r`. Best score; ties to the lower candidate ID. Pure chooser `AiAbilities.ChooseRaise(view, caster, covered, ownRaises, entry, homes, out FixVec2 target)` returns the score.
6. If the best score is at least `min_enemy_supply`: emit `AiIntent.RaiseGround(g.Id, p_c)`; add every counted enemy inside that patch to `covered`; set `OwnRaises[tile index of c] = view.Tick + _memory.CommandDelayTicks + view.RaiseDurationTicks`. The caster is not taken into `_controlled` (it keeps its stance orders).

What this does in play, with no extra mode: in Defend, the enemy push at the base is slowed where the army and the Rooted Titan shoot it (home weight); while attacking or holding, the densest enemy ground group within 5.5 tiles of a Guardian is slowed, which is what lets Bruisers reach kiting ranged units; in a retreat, the pursuers nearest the Guardian are slowed. Several Guardians never stack on one group in one think (`covered`) and never re-raise a patch they hold (`OwnRaises`). The AI never raises without visible enemies, so it does not keep a choke raised on purpose (Q-7).

**Rejection pre-checks** (the AI's raise is never refused): `unknown_unit` and `not_owner` (own live unit), `no_ability` (ID from the Sim's own list), `under_construction`, `out_of_bounds` (a tile centre on the map), `out_of_range` (the margin covers movement during the command delay), `on_cooldown` (`AbilityReady`).

| Key (`abilities.raise_ground`) | Unit | Range | Value (placeholder) |
| --- | --- | --- | --- |
| `min_enemy_supply` | weighted enemy supply in the patch | 0.5 to 200 | 4 (two Talons; one Talon at home) |
| `home_radius_tiles` | tiles | 0 to 64 | 12 (the `defend_radius_tiles` value) |
| `home_weight` | multiplier | 1 to 10 | 2 |
| `range_margin_tiles` | tiles | 0 to 4 | 0.5 |
| `max_commands_per_think` | commands | 0 to 40 | 4 |

---

## 4. Recasting (`abilities.recast`, rule RC and the station step)

### 4.1 Purpose and trigger

**Purpose (default of Q-1):** recasting is the AI's fast fix when its standing army cannot hit a layer the enemy fields as much as the current army mix says it should, for example Bruisers standing idle under Roc Riders. New production already follows the mix (rule P); a recast converts units that exist, supply-neutral, for 25 percent of the target's cost plus any upward difference (Bruiser to Lancer 25 c + 31 r and 15 s, against 100 c + 25 r and 22 s for a new Lancer). The counter scores choose the target through the mix; no unit is named in code. Because the trigger compares the army with the mix, rule P and rule RC pull the same way and do not undo each other.

Per think, for each layer L in the order Air, Ground, Water:
- `e_L` = share of the enemy model's army supply on layer L: the sum of `M(t) x supply(t)` over model types t whose definition layer is L, divided by the same sum over all model types (`AiIntel.ModelCounts`; 0 when the model is empty).
- `m_L` = share of the mix weight in force this think (`_composition`; the counter-mix under `use_counter_mix`) on units whose weapon `CanTarget(L)`.
- `a_L` = share of own complete army units (not the active scout; by count; casters included) whose weapon `CanTarget(L)`; 0 when the army is empty.
- `gap_L = m_L - a_L`.

**Hysteresis:** when `RecastActive` is false it becomes true, with `RecastLayer` = the L with the largest `gap_L` (ties in the order Air, Ground, Water) among those with `e_L >= min_enemy_layer_share` and `gap_L >= start_gap`. When true it stays true while `e_RecastLayer >= min_enemy_layer_share` and `gap_RecastLayer >= stop_gap`; otherwise it becomes false (it may restart on another layer on the next think). Against Water and in the mirror every Earth unit hits ground and water, so no gap there is above 0: in practice rule RC acts only against air.

### 4.2 Station step

When the plan has `abilities.recast` and `RecastActive` is true (after the hysteresis update): if the own station count (complete, under construction, or a pending build order of a station ID, counted as rule 3 counts structures) is below `station_max`, own army supply is at least `min_army_supply`, the stance is not Defend and no visible enemy army unit stands within `safe_radius_tiles` of the own HQ, build one station: definition = the first ID of `view.RecastStationIds` (ordinal) whose unit belongs to the plan's faction and whose requirements are met; `TryBuild(definition, null, false, AiBudget.Production)` (HQ-ring site and nearest free worker, as every structure), **only if its cost can be paid now** after reservations. No reservation is made, so the station never delays a unit or structure the earlier rules wanted. At most one station order per think.

### 4.3 Rule RC

Runs after the station step. Stations = own complete units whose definition ID is in `view.RecastStationIds`, ascending ID.

1. **Walks first**, ascending unit ID. Drop the walk (the unit is released: no intent from rule RC, and it gets stance orders this think) when: the unit or its station is gone or the station is not complete; the stance is Defend or Retreat; a visible enemy army unit stands within `safe_radius_tiles` of the unit or the station; `view.Tick - StartTick > SecondsToTicks(walk_timeout_seconds)`; or `RecastActive` is false. Otherwise the unit joins `_controlled`, and:
   - **In range**, that is `|u - s|^2 <= (view.RecastRangeTiles - range_margin_tiles + u.Radius + s.Radius)^2` with definition radii: re-check the pre-checks of 4.4; when they pass, emit `AiIntent.RecastUnit(u, s, into)`, take the price out of the think's ledger as `Pay` does, and drop the walk; when they fail, drop the walk (released).
   - **Not in range:** unless the unit already moves to its stand point (`SameGoalSquared`), emit `AiIntent.Move(u, stand point)`. Stand point: the centre of the first of the station tile's eight neighbours (`TerrainGrid.NeighbourDx/Dy` order) that is on the map, not blocked in the view, and nearest the unit (squared distance; ties to the lower neighbour index).
2. **New walk**, at most one per think, only when all hold: `RecastActive`; at least one complete station; stance Massing; own army supply at least `min_army_supply`; walks plus queued entries at all stations below `max_in_flight`; `LastRecastOrderTick < 0` or `view.Tick - LastRecastOrderTick >= SecondsToTicks(order_interval_seconds)`.
   - **Target `into`:** among the mix's unit IDs with weight above 0 whose weapon `CanTarget(RecastLayer)`, that are mobile, non-worker, non-HQ units of the plan's faction, not a key of `abilities.casters`, and whose requirements are met (`RequirementsMet`): the largest weight; ties to the ordinally lower ID. None: no walk.
   - **Station:** the complete station with the fewest walks plus queued entries; ties to the lower ID.
   - **Source unit:** own complete army units, ascending ID, that are not in `_controlled`, not in the attack group, not the active scout, not in the harass group or fallen back; whose weapon cannot target `RecastLayer` (an unarmed unit never; Earth has none); whose definition ID is not a key of `abilities.casters` (so the AI never recasts a Guardian, and never resets a raise cooldown that way); whose value `cost_common + counter_rare_cost_weight x cost_rare` is at most the target's (no value is thrown away; this rules out a Siege Beast into a Lancer); and with no visible enemy army unit within `safe_radius_tiles` of it. Pick the one nearest the station; ties to the lower ID.
   - The pre-checks of 4.4 must pass now (they are re-checked on arrival). Then add the walk (`Station`, `Into`, `StartTick = view.Tick`), set `LastRecastOrderTick = view.Tick`, put the unit in `_controlled`, and emit the `Move` to the stand point, or, when already in range, the recast at once as in step 1.
3. Every intent of rule RC (moves and recasts) counts against its `max_commands_per_think`; when it is reached, the remaining walks get no intent this think but stay in `_controlled`.

### 4.4 Pre-checks against every `recast_unit` rejection (`earth_faction.md` 2.3, `RecastUnitCommand.cs` 57-170)

| Rejection | Pre-check |
| --- | --- |
| `unknown_unit`, `not_owner` | own live unit from the view |
| `not_recastable` | source is an army unit (mobile, not worker, not HQ) of the own faction with speed above 0 |
| `no_station`, `under_construction` | station from `view.RecastStationIds`, own, complete |
| `cannot_recast_into` | target chosen as in 4.3 step 2; different from the source's own ID |
| `missing_prerequisite` | `RequirementsMet(target)` |
| `out_of_range` | the in-range test of 4.3 step 1, with the margin |
| `queue_full` | station queue count plus recasts emitted at it this think below `view.MaxQueueLength` |
| `insufficient_resources` | price payable from the think's ledger after reservations (`_common - _reserveCommon`, `_rare - _reserveRare`; with `use_budget_queues` only the free money, `FreeCommon()` and `FreeRare()`) |
| `supply_cap` | `view.SupplyUsed - supply(source) + supply(target) <= view.SupplyCap` |

**Price** (`AiAbilities.RecastPrice`, pure; the Sim's formula exactly): per resource k, `fee_k = FloorToInt(FromInt(cost_k(into)) x view.RecastCostFraction)`, `diff_k = view.RecastPaysCostDifference ? max(0, cost_k(into) - cost_k(source)) : 0`, `pay_k = fee_k + diff_k`. Rule RC runs after rule 5 (Produce) and rule 5b, so production and its reservations come first and a recast spends only what is left.

| Key (`abilities.recast`) | Unit | Range | Value (placeholder) |
| --- | --- | --- | --- |
| `min_enemy_layer_share` | fraction of enemy model army supply | 0.05 to 1 | 0.15 |
| `start_gap` | fraction (mix share minus army share) | 0.01 to 1 | 0.15 |
| `stop_gap` | fraction | 0 to `start_gap` | 0.05 |
| `min_army_supply` | supply | 1 to 200 | 12 |
| `safe_radius_tiles` | tiles | 2 to 40 | 10 |
| `max_in_flight` | units walking plus entries queued at stations | 1 to 10 | 3 |
| `order_interval_seconds` | seconds | 0 to 120 | 5 |
| `walk_timeout_seconds` | seconds | 5 to 300 | 30 |
| `range_margin_tiles` | tiles | 0 to 2 | 0.5 |
| `station_max` | structures | 0 to 4 | 1 |
| `max_commands_per_think` | commands | 0 to 40 | 4 |

**Thrash guards, together:** hysteresis on the gap (start 0.15, stop 0.05); a source cannot hit the layer and a target can, so the reverse recast is never wanted for the same layer; casters are never source or target; one new walk per 5 s and at most 3 in flight; no recast in Defend or Retreat, near visible enemies, or of a unit in the attack group.

---

## 5. Production gaps: the casters must exist

| Gap (E-M) | Cause in the code and data | Minimum change |
| --- | --- | --- |
| Guardian rarely trained (2.3 % of trained combat units against Skai, 0.2 % against Water), never raises | plan weight 0; the counter-mix keeps it near 0 | `abilities.casters`: one Guardian per 16 army supply, at most 2, once the enemy fields ground or water units (1.3); research through RQ-1 |
| Shaping Structure never built | no build-order step, no rule | station step (4.2), only while rule RC is active |
| Gravity Spire never casts | `use_casts` false | `abilities.grounding` (section 2); still built by rule SD |
| Siege Beast never trained | plan weight 0; it needs the Resonance Vault standing **and** research, and RQ-1 skips a unit whose first unmet requirement is a structure (`AiBrain.cs` 2425-2428), so nothing builds the Vault for it | opening `earth_siege` (below): the Vault in its build order, the Siege Beast in its composition |

**Openings (variety of tactics, Q-2).** The `earth` plan's `openings` grow from one to three. `AiVariety` already draws one opening per match from the controller's own variety stream; this is the same single draw over three entries, and only Earth controllers make it. Every value is a placeholder; comment lines follow the existing opening comments.

| `id` | `weight` | `build_order` (structure, count, at supply used) | `composition` | `handover_seconds` | `expand_at_seconds` | `early_expansion_seconds` | `attack_army_supply` | `attack_min_supply` |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `earth_standard` | 40 (was 1) | as today | as today (Bruiser 55, Sentinel 5, Lancer 5, Guardian 0, Siege Beast 0) | 300 | 240 | 0 | 8 | 14 |
| `earth_guardian_line` | 30 | as `earth_standard` | Bruiser 50, Sentinel 5, Lancer 10, Guardian 10, Siege Beast 0 | 420 | 240 | 0 | 12 | 18 |
| `earth_siege` | 30 | Forge Ring 1 at 0; Column Cluster 1 at 6; Forge Ring 2 at 12; Resonance Vault 1 at 16; Column Cluster 2 at 18 | Bruiser 45, Sentinel 5, Lancer 10, Guardian 0, Siege Beast 10 | 480 | 240 | 0 | 16 | 24 |

Interaction with `use_counter_mix`: before 8 supply of enemy army is known the opening's composition is most of the mix; afterwards it is 30 percent of it (`1 - counter_weight`) until the handover, then the plan's composition takes that 30 percent. So the openings shape the first five to eight minutes (Guardian or Siege Beast research bought early by RQ-1, the Vault standing), and the casters rule keeps Guardians after the handover. The plan-level `composition` does not change (Q-3).

**Not covered here** (open questions, not rules): an anti-air floor in the mix (Fire's rule AI-1, package F4, not built; Q-4); the raid response and raid workers of `ai_production_defence.md` (top-level switches, off in `aggressive_s5`; turning them on moves the Skai-versus-Water pin; Q-5); a Spire at every drop-off once enemy air is seen (Q-8).

---

## 6. Attunement and the worker line

- **Attunement is passive** (`earth_faction.md` 2.2): it rides on every landed hit, so the AI uses it with no rule. Rule RC never recasts in a fight, so the loss of Attunement on recast (new ID) costs little: resistance fades 5 percent per 10 s out of combat anyway. The AI does not read `TryGetAttunement`.
- **The worker line against air raids**, as far as abilities and built mechanisms reach: the Spires that rule SD puts at raided drop-offs now ground raiders (section 2), and a grounded flyer is hit by Quarriers (3 kinetic, G W), Bruisers and the Titan. Nothing else is added (Q-5, Q-8).
- **No other active Earth command exists.** The Sim's Earth script kinds are `raise_ground` and `recast_unit` (`earth_faction.md` 2, `ScriptParsers`); the Spire uses the core `cast_grounding`; root and uproot of the Titan are core HQ commands the AI already issues.
