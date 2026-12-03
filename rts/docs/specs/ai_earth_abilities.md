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

---

## 7. Core changes and pins

**Core changes: none.** Every read is an existing public member (section 0). No step, hash, codec, protocol (3) or replay format (2) change. If a builder finds a Sim change unavoidable it stops and reports; the coordinator then numbers it here (C-A1, ...) with its pin impact before anything is built.

**Pins.** Unchanged in every package (test A1-8): the `aggressive_s5` Skai-versus-Water trace (`47bac1d5b3cba903`, end tick 10557; `AiEarthPlanTests.Ai1`, `FightSimTests`), the `aggressive_s3` self trace (end tick 14986, hash `c57fe2624e9285c9`, signature `4c225c548f969261`; `AiVarietyTests`), smoke, economy_smoke, earth_smoke and `tutorial_01` (no Sim, tuning or script change), and every `--fights` and `--hq-floor` record (no AI there). The guarantee is section 1.4. Moved on purpose: every game with an Earth AI player; A5-4 pins two of them afterwards. `HANDOFF_UNITY.md` needs no hash update; the PC session's skirmish AI simply plays Earth with abilities once the packages are merged.

---

## 8. Build packages

Every package: Sonnet builder; only `rts/src/Ai`, `rts/data/ai` and (A1) `rts/tools/BalanceHarness` and their tests; no `rts/src/Sim` file. Each package then gets a `sim-reviewer` pass (AI determinism, fog, pre-checks), as every earlier AI package. Each package's data edit goes into the seven profiles of section 0 identically, with comment lines. Each package runs `dotnet test rts/RtsGame.sln` and A1-8. Default set-up for brain tests: a real `greybox_1v1` simulation (flat at height 1 for x 14 to 33, y 15 to 19), P0 `earth`, P1 `skai` unless stated, units spawned by script and `AiBrain.Decide` run on the built view, as `AiMechanicTests` does; profile `aggressive_s5` as shipped after the package, edited per test where stated. Test files: `rts/tests/Sim.Tests/Ai/AiAbilityPlanTests.cs` (A1), `AiEarthAbilityTests.cs` (A2 to A5).

### A1: the path without behaviour (plumbing, parser, harness detectors)

Files: `AiProfile.cs` (types, parse, `WithOrders`, forced copy), `AiWorldView.cs` (1.5), `AiIntent.cs` (1.6), `AiMemory.cs` (1.7), `AiBrain.cs` (support-entry list in `Produce`, `TrainSupport`, `SupportWanted`, `SupportNeedMet`, `ResearchForMix`; `CastGrounding` parameters; the `Abilities` call), `AiBrainAbilities.cs` and `.meta` (an empty `Abilities` that runs no rule yet), `AiAbilities.cs` header; `tools/BalanceHarness/MechanicDetectors.cs`: two detectors **appended at the end of `All`** (existing report rows keep their order): `raise_ground` ("GroundRaisedEvent (the owner)") and `recast` ("UnitRecastEvent (the owner)"), both applicable when the faction's `mechanic_id` equals `TailoringMechanic.MechanicId` (the pattern of the existing `momentum` detector; the harness is a tool and may name Sim faction types). No data change.

- A1-1 Every shipped profile parses and every plan's `Abilities` is null; a plan built with the old constructor arguments has `Abilities` null.
- A1-2 A test edit adding the full `abilities` block with the values of 1.3, 2, 3.2 and 4.4 to `aggressive_s5`'s `earth` plan parses, and every key reads back its value.
- A1-3 Validation, one case per key: one step below the minimum and above the maximum are rejected with a message naming the file and the key; an unknown member of `abilities` or of any sub-object is rejected; `"abilities": {}` is rejected; a caster that is not a unit of the plan's faction, is a structure, a worker or an HQ, or is also a `support_units` key is rejected; `needs` with an unknown layer or a repeated layer is rejected; `stop_gap` above `start_gap` is rejected.
- A1-4 `WithOrders` and the forced-opening copy keep the same `Abilities` object.
- A1-5 View: a Guardian of P0 shows `RaiseReadyTick` 0; after a scripted `raise_ground` accepted on tick T, the view built at T+1 shows T+900 (equal to `TryGetRaiseReadyTick`); enemy units show 0; in a Skai-versus-Water simulation every unit shows 0. The view's tuning fields equal `earth.json`: `RaiseUnitIds` ["earth.guardian"], range 6, radius 1, duration 600 ticks at 20 ticks/s, stations ["earth.shaping_structure"], recast range 3, fraction 0.25, pays difference true.
- A1-6 `AiIntent.RaiseGround(g, p)` becomes a `RaiseGroundCommand` with caster g and target p; `AiIntent.RecastUnit(u, s, "earth.lancer")` becomes a `RecastUnitCommand` with unit u, station s, into `earth.lancer`; through `AiCommandWriter` both take consecutive sequence numbers.
- A1-7 The support-entry refactor is neutral: every existing P2 and P2b test (`AiMechanicTests` M2-5 to M2-8, SN-1 to SN-7) passes unchanged.
- A1-8 Pins of section 7 unchanged (run in every package).
- A1-9 Detectors: a scripted Earth game with one accepted raise and one accepted recast gives `mechanics` `raise_ground` 1 and `recast` 1 for the Earth slot; both are applicable to `earth` and not to `skai` or `water`; the detector list before them is unchanged.

### A2: casters and Spire grounding

Files: `AiBrainAbilities.cs` (rule `grounding`), data `abilities.casters` and `abilities.grounding` (values of 1.3 and 2).

- A2-1 Forge Ring complete and idle, `earth.guardian_plans` granted, own army 16 complete Bruisers (32 supply), a Skai Talon seen (ground in the model): Decide emits one `Train(forge ring, earth.guardian)`. With 2 Guardians owned: no Guardian train. With 7 Bruisers (14 supply): none. With only Roc Riders in the model: none.
- A2-2 As A2-1 without the research and with an idle complete Resonance Vault: RQ-1 emits `Train(vault, earth.guardian_plans)`; with no Vault: a `Build` of `earth.resonance_vault`.
- A2-3 As A2-1 with `use_counter_mix` true and an enemy model of Talons only (Guardian mix weight 0): the Guardian is still trained, before rule P's first train.
- A2-4 A complete Gravity Spire and a visible Skai Roc Rider (supply 3) 5 tiles away: one `CastGrounding` from the Spire at the Roc's position; submitted, it is accepted (a `GroundingCastEvent`). With `min_air_supply` 4: none. Spire with `GroundingReadyTick` beyond tick plus command delay: none. Spire under construction: none.
- A2-5 With `use_casts` true by test edit and the plan entry present: exactly one cast per ready Spire per think.
- A2-6 P0 `skai` with a spawned, ready Stormcaller and a visible P1 `skai` flyer clump of supply 3 or more in range, profile `aggressive_s5`: no `CastGrounding` (the Skai plan has no `abilities` and `use_casts` is false).
- A2-7 Inventory: the `abilities` block is present and byte-identical in the seven profiles and absent from every other profile and every Skai or Water plan; the candidate line-diff tests (`EC9_*` and siblings) pass unchanged.
- A2-8 Traced `earth_vs_skai` (the `AiEarthPlanTests.Ai2` set-up: seed 20261026, 2400 s): at least one Guardian trained; no `cast_grounding` by Earth rejected; AI-2's rejection bar holds.

### A3: Raise Ground

Files: `AiAbilities.cs` (`ChooseRaise`), `AiBrainAbilities.cs` (rule RG), data `abilities.raise_ground` (3.2). Brain tests edit `home_weight` to 1 unless stated.

- A3-1 Guardian at (16.5, 17.5); Skai Talons A (20.5, 17.5), B (21.5, 17.5), C (21.5, 16.5) spawned in that order: one `RaiseGround` from the Guardian at (20.5, 17.5) (A, B and C each score 6; tie to A, the lowest ID). Submitted, it is accepted and `ground_raised` reports more than 0 tiles.
- A3-2 Only A and B (score 4): a raise; only A (score 2): none; only A with `min_enemy_supply` 2: a raise.
- A3-3 A group whose nearest candidate tile centre is 5.6 tiles away: none; 5.5: a raise. Three Roc Riders 4 tiles away: none. Talons on tiles the team does not see: none.
- A3-4 After A3-1's raise is applied on tick T (ready T+900): no raise from that Guardian on any think with `T+900 > tick + delay`; on the first think with `T+900 <= tick + delay` it may raise again.
- A3-5 Guardians g1 < g2, both in range of A, B, C, and g2 also in range of two more Talons D, E standing 4 tiles from A (outside A's patch): g1 raises at A, g2 at D (D, E score 4, tie to the lower ID); without D and E only g1 raises.
- A3-6 After A3-1 a second ready Guardian on the next think, same Talons: no raise at that patch (they weigh 0 under `OwnRaises`); once the entry has expired (tick T+600 and later) they count again.
- A3-7 Two groups of equal supply both in range, group P within 12 tiles of the own Titan, group Q outside with the lower candidate ID: `home_weight` 2 gives P; 1 gives Q.
- A3-8 The same view and memory twice give the same intents.
- A3-9 Traced `earth_vs_skai` and `earth_vs_water` (seed 20261026, 2400 s): Earth issues at least one `raise_ground` in each, and none is rejected.

### A4: Recasting and the station

Files: `AiAbilities.cs` (`RecastPrice`), `AiBrainAbilities.cs` (hysteresis, station step, rule RC), data `abilities.recast` (4.4). Brain set-up: P0 Earth with a Rooted Titan, 1000 c and 500 r, a complete Forge Ring; by test edit `use_counter_mix` false and the plan composition Bruiser 50, Lancer 50 (so `m_Air` = 0.5), and the openings removed so the plan composition is the mix.

- A4-1 Own army 10 Bruisers and 2 Lancers (`a_Air` 2/12, gap 0.33), enemy model 4 Roc Riders and 6 Windrunners (`e_Air` 12/18): `RecastActive` becomes true with layer Air. With 1 Roc Rider and 27 supply of ground units (`e_Air` 0.1): stays false. Hysteresis: gap 0.10 while false stays false; gap 0.10 while true stays true; gap 0.04 while true becomes false.
- A4-2 A4-1 active, army supply 24, no station: one `Build` of `earth.shaping_structure`. A station under construction or a pending build order of one: none. 100 c free after reservations: none, and no reservation is added (rule P's next purchase is the same as without rule RC). Stance Defend: none. Army supply 10: none.
- A4-3 A complete station S: the eligible Bruiser nearest S gets `Move` to the stand point (the first unblocked neighbour of S's tile nearest the Bruiser) and gets no stance order this think; on the next think, unmoved: no second walk (5 s interval) and no repeated move (same goal).
- A4-4 The walking Bruiser within range: `RecastUnit(bruiser, S, earth.lancer)`; an intent later in the same think sees 25 c and 31 r less in the ledger; submitted on tick T it is accepted (`unit_recast`) and a Lancer appears on T+299.
- A4-5 A visible Skai army unit 9 tiles from S: no new walk, an existing walk is dropped and that unit gets stance orders; at 11 tiles the walk goes on. Stance Defend or Retreat: walks dropped, none started. A walk older than 30 s: dropped. A unit in the attack group: never chosen.
- A4-6 With layer Air, Lancers and Sentinels are never sources; a Siege Beast (value 380 against 125) is never a source; with `abilities.casters` holding `earth.lancer` by test edit the Lancer is not a target and the Sentinel is chosen.
- A4-7 24 c free: no walk; 30 r free: no walk; at the supply cap a Bruiser into a Lancer is still started (equal supply); a target of higher supply at the cap (test edit giving the Lancer supply 3): no walk; station queue at `max_queue_length`: none; 3 in flight: no fourth.
- A4-8 A target whose requirement is unmet (test edit adding a research to the Lancer's `requires`): the Sentinel is chosen; with no eligible target: no walk.
- A4-9 Traced `earth_vs_water` (seed 20261026, 2400 s): no `recast_unit` and no Shaping Structure. Traced `earth_vs_skai`: at least one Shaping Structure completed, at least one `recast_unit` accepted, none rejected.
- A4-10 The same view and memory twice give the same intents.

### A5: openings and Earth regression pins

Files: data (section 5 openings); `AiOpeningTests` expectations.

- A5-1 The three Earth openings load with the values of section 5; over 48 seeds each is drawn at least once.
- A5-2 `earth_siege` forced (forced-opening copy): a traced 900 s `earth_vs_water` game completes `earth.resonance_vault` and queues `earth.siege_beast_plans`.
- A5-3 `earth_guardian_line` forced: `earth.guardian_plans` is queued before 420 s.
- A5-4 The builder records hash, end tick and play signature of the traced `earth_vs_skai` and `earth_vs_water` games (seed 20261026, 2400 s) after A5 and pins them in `AiEarthAbilityTests`, each with a comment naming this spec as the cause. A1-8 unchanged.

### A-M: measurement (no code; report `rts/docs/reports/ai_earth_abilities/`)

After A1 to A5 are merged. Release build, `RTS_CHUNK_GAMES=1`, `--jobs 4`, as `reports/earth_first/README.md`: `--data rts/data --balance --profile aggressive_s5 --maps prototype_1v1 --matchups earth_vs_skai --games 72`, the same for `earth_vs_water` (72) and `earth_vs_earth` (24), one base seed for all three cells.

**Seed.** A fresh base seed chosen by the builder at run time: after `git fetch`, `git grep -q -w <seed> <branch>` finds it on none of the branches of `git branch -r` (and the same check finds a known spent seed, so the check works); never 20261128, 20261219 or 20261223, nor any seed spent before (20261205 and the list in `reports/earth_first/README.md`). It is written down only in the report, after the run, so this spec deliberately names none. Each cell runs once.

**Reported per game and summed** (from `balance.jsonl` and the A1 detectors): opening drawn; Earth `raise_ground` casts; Earth `recast` count with from and into; Earth grounding casts (`downdraft` detector, the Spire's); Guardians and Siege Beasts trained; Shaping Structures, Resonance Vaults and Gravity Spires completed; Lancer and Sentinel share of combat units trained; then, as information, the result (wins with Wilson interval), median length, `worker_losses`, `worker_losses_pre_overrun`, army supply at 180, 300 and 450 s, and the same figures from `reports/earth_first` beside them.

**Use checks, fixed now** (they test that the build works, not who wins; a failure is a fault to diagnose):

| ID | Pass when |
| --- | --- |
| U-1 | Earth casts `raise_ground` at least once in at least 60 of 72 games of `earth_vs_skai` and of `earth_vs_water` |
| U-2 | Earth trains at least one Guardian in at least 60 of 72 games of each cross cell |
| U-3 | Earth recasts at least once in at least 36 of 72 `earth_vs_skai` games, and never in `earth_vs_water` or `earth_vs_earth` (no enemy flyers there) |
| U-4 | Earth casts grounding in at least 75 percent of the `earth_vs_skai` games in which it completed a Gravity Spire |
| U-5 | Earth trains at least one Siege Beast in at least half of the games in which `earth_siege` was drawn |

**Standing rule.** No threshold, key or weight of this spec changes because of the results. One revision round is allowed for failed use checks (diagnosis, then one fix of a rule or a key, re-run on a new fresh seed); then the developer decides. Win rates are information, not a gate.

---

## 9. Questions for the developer

The developer delegated these on 3 Dec. Every default below is **decided by coordinator, 3 Dec, open at playtest**; the build runs on it.

| # | Question | Default |
| --- | --- | --- |
| Q-1 | What is recasting for in the AI: closing a layer gap between the army and the mix (air in practice), or converging the army on the mix in general? | Layer gap only (4.1). It acts against Skai's flyers and stays out of the Water and mirror matchups. |
| Q-2 | Which tactical variety: how many Earth openings, which, and with what weights? | Three openings, 40 / 30 / 30: standard, Guardian line, siege (section 5). |
| Q-3 | Should the plan-level composition give the Siege Beast or Guardian weight after the handover? | No. The Siege Beast comes only from `earth_siege`; Guardians after the handover come from `abilities.casters`. |
| Q-4 | Apply Fire's anti-air floor (rule AI-1, package F4) to Earth once it is built? | No. Earth's anti-air share follows the counter-mix and rule RC; revisit after A-M. |
| Q-5 | Turn on the raid response and raid workers (`ai_production_defence.md`) for the main AI? | Not here: they are top-level switches and would move the Skai-versus-Water pin; a separate decision. |
| Q-6 | Should the raise style vary per match (a drawn home-first or front-first weight)? | No draw; one rule with `home_weight` 2. Variety comes from the openings. |
| Q-7 | Several Guardians can keep a choke raised for good (Earth E5 note). Should the AI do that on purpose? | No. It raises only under visible enemies (3.2). |
| Q-8 | Build a Gravity Spire at every drop-off once enemy flyers are seen, beyond rule SD's raid step? | No. Rule SD as built; the Spire now casts. |
| Q-9 | How many Shaping Structures? | One (`station_max` 1). |
| Q-10 | How many Guardians? | One per 16 army supply, at most 2, only once the enemy fields ground or water units. |
| Q-11 | Should the AI use a station to save a dying unit (the escape of Earth Q-7)? | No. Rule RC never recasts near visible enemies. |
| Q-12 | Is Burnout (Fire) an active ability? | For `fire_faction.md`. If it is, it joins rule AB as section 1.1 describes; if passive, no AI work. |

---

## 10. Out of scope

- Any Sim, tuning, unit, map or combat number change; any Earth or Skai balance change.
- Fire's rules (in `fire_faction.md`); Water and Skai casting (`use_casts` stays false in `aggressive_s5`).
- Raid response, the threat map, the anti-air floor, walls and wall breach for Earth (Q-4, Q-5; walls: `use_walls` false in `aggressive_s5`).
- Recasting for anything but a layer gap; recasting into or out of casters; the escape use.
- Unity work: none is needed (the AI runs inside the existing skirmish controller); the PC session repeats no hash check for this spec.
- Maps other than `prototype_1v1` in the measurement.

## Amendments at merge (coordinator, 3 Dec 2026)

- 4.3 step 2: a new recast walk also requires the station to be safe (no visible enemy within the safe radius of the station); the build has this check and test A4-5 depends on it.
- 4.4: with shipped costs (Bruiser 125, Sentinel 100, Lancer 125) the only reachable recast is Bruiser into Lancer; the Sentinel fallback never starts a walk. `queue_full` cannot occur while `max_in_flight` (3) is below the station queue length (5).
- 3.2: raise range minus margin must stay at or above 0; the build clamps reach to 0.
