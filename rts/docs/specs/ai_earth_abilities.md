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
