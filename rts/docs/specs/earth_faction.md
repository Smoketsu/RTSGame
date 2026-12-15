<!-- rts/docs/specs/earth_faction.md -->
<!-- Build spec for the Earth faction (Phase 4): identity from the design material the repository holds, the Tailoring mechanic (Attunement, Recasting, raised ground) as an IFactionMechanic plug-in with ID "tailoring", the roster in the existing unit-data fields, measured equal-value fights against Water and Skai (with a separate estimate of the unbuilt Attunement), the faction-neutral core hooks, build packages E1 to E5 with acceptance tests, the measurement plan, the PC-session and art hand-offs, and the open questions with defaults. Every number not given by the design doc is a placeholder. Part of rts/docs/specs (index: README.md); built by Sonnet builders, each Sim package reviewed by the sim-reviewer. -->
# Spec: the Earth faction (mechanic ID `tailoring`)

**Revision 2.1, 2 Dec 2026**, against `main` at `c62556a`. Changes (decisions the developer delegated to the coordinator, 2 Dec):
- Q-8 answered yes: new faction-neutral weapon key `air_damage_multiplier` (core change C3, section 5; built in E1, tests E1-9 to E1-14).
- Lancer retuned with it (3.1, 4): 110 health, 21 blast, `air_damage_multiplier` 0.75, `structure_damage_multiplier` 0.3; it now wins or holds most ground pairs and stays Earth's anti-air unit.
- Q-10 accepted (Bruiser-led AI plan, kiting checked by the first AI games, E-M); every other question runs on its default (section 7).

**Revision 2, 1 Dec 2026**, against `main` at `2d12865` (revision 1: 30 Nov, `bf048b6`). Changes, all from the developer's review of 1 Dec:
- Recast units keep their health fraction; recast time adds any upward build-time difference (2.3). Recast units ignore rally points.
- Raised ground slows enemies of the raiser's team in every match, with or without a flooding player (2.4; Q-5).
- Attunement is off for structures and Rooted HQs by default; an Uprooted Titan attunes (2.2).
- Roster rebuilt from measured `--fights` sweeps, not paper: the Lancer now hits ground, water and air; Bruiser stronger; Guardian dome and Siege Beast cut; AI composition re-sized (3, 4).
- Code-check corrections: queue timing, supply and rejection order, harness, AI-intel and campaign counting of recasts, the Unity queue bar, fight-settings pins, C2 sites, test set-ups (5, 6).

**Ground rules.** Data-driven: every number is in `rts/data` (unit files, `tuning/earth.json`), and every number the design doc does not give is a **placeholder**. The core never names Earth: the mechanic compares its own ID with the owner's faction `mechanic_id`, as Momentum does. Determinism: `Fix64` and integers only, sorted-ID iteration, no random draws, a stated order for every loop.

---

## 1. Identity and how it plays

### 1.1 What the repository holds of the design doc

The Game Design Proposal (26 Oct, updated 16 Nov) is outside the repository and its Earth section is **not** quoted in it. The only Earth statements found:

| # | Statement | Where the repository quotes it |
| --- | --- | --- |
| D1 | **Tailoring** includes **Recasting**: "Recasting takes 15 s, for 25% of cost." | `src/Sim/Factions/Earth/README.md`; `data/tuning/earth.json` |
| D2 | **Attunement**: "+1% per hit, capped at 30%, fading by 5% every 10 s"; per damage type; fades "while out of combat". | same |
| D3 | "Skai fly over it, water floods it, earth raises it, and later fire scorches it." | `decisions/ADR-006-terrain-model.md` |
| D4 | "When earth raises ground under water, the water moves to the lowest neighbouring tiles in a fixed order." | `specs/flooding.md` 1 |
| D5 | "Every faction can force flyers to land." Sources include the **Gravity Spire**. | `specs/statuses.md` 1 |
| D6 | The **Shaping structure** (recasting) and the **Gravity Spire** (static defence that grounds flyers). | `art/CONCEPT_BRIEF.md`, round 18 |
| D7 | "The median water versus earth match lasts at most 1500 s". | `specs/balance_harness.md`; `tuning/harness.json` |
| D8 | Phase 4: "Earth, Tailoring, three new matchups." | archived plan revision 2 |
| D9 | "Stone constructs held together by energy"; "Heavy, built from hexagons"; "living constructs with bodies, heads and limbs." | `art/CONCEPT_BRIEF.md` |
| D10 | Titan HQ: "the slowest and toughest headquarters in the game." | `art/concept/round18/shots.json` (art prompt, **not verified**) |
| D11 | Approved art: sentinel, bruiser, titan (round 10); Titan both states and seven buildings (round 20). Round 22 (worker, anti-air lancer, guardian with hex shield, siege beast) awaits the developer's marks. | `art/CONCEPT_BRIEF.md` |

Everything else is **my proposal**, with a question in section 7 where the doc is silent.

### 1.2 How Earth plays (proposal on D1 to D11, corrected by measurement)

- **Slow, heavy, hard to wear down.** Mobile units move 1.4 to 2.2 tiles/s (Skai 2.0 to 4.0, Water dry 1.3 to 4.1). Earth out-lasts; it does not out-run.
- **A melee line that walks through domes.** Measured (section 4): Earth's ranged units lose to Water's dome-and-melee army as Skai's do; the Bruiser, melee and so ignoring domes, is the unit that holds against Water. The AI composition is Bruiser-led (Q-10).
- **Adapts to what hits it (Attunement, D2).** Many small hits of one type harden a unit fastest; big hits barely do.
- **Re-tailors its army (Recasting, D1, D6).** A unit becomes another Earth unit at the Shaping Structure, keeping its damage.
- **Reshapes the ground (D3, D4).** Raised ground sheds flood water and slows enemies crossing it.
- **Matchups.** Earth against Water is the long positional matchup (D7). Earth against Skai is durability against mobility; Skai's kinetic chip is what Attunement eats.

### 1.3 Earth and kiting (`proposals/skai_early_numbers.md`)

The AI kites when its range exceeds the enemy's by at least 2 and its base speed is at least 0.8 of the enemy's (`roster_numbers_1.md` 1.2).
1. The Sentinel (range 5, speed 2.2) is out-ranged by 1 by the Talon (6), equal to the Spoutling (5), and out-ranges the Windrunner and Reef Runner (4): no early unit has the 2-tile gap.
2. The Bruiser (melee, 2.2) is kitable by Windrunner, Talon, Reef Runner, Spoutling, Stormcaller and Brinecaster (all at least 1.76 tiles/s). The fight tool has no kiting, so section 4 does not show this cost; the AI runs of E-M will.
3. Stormcaller and Brinecaster (range 7, speed 2.0) can kite the Sentinel (gap 2; 2.0 at least 1.76). The Siege Beast (range 9) and Lancer (range 7) answer them.

---

## 2. The mechanic: Tailoring (`IFactionMechanic`, ID `tailoring`)

Files in `rts/src/Sim/Factions/Earth/`: `TailoringMechanic.cs`, `AttunementState.cs`, `TailoringEvents.cs`, `RecastUnitCommand.cs`, `RecastUnitCodec.cs`, `RecastUnitScriptParser.cs`, `RaiseGroundCommand.cs`, `RaiseGroundCodec.cs`, `RaiseGroundScriptParser.cs`. Registered in `Factions/BuiltInMechanics.cs`: mechanic, both codecs, both parsers; `ScriptParsers` stays sorted by `Type` (ordinal: `cast_wave`, `raise_ground`, `recast_unit`). `README.md` there is replaced.

**Tailoring unit:** a unit whose owner's faction has `mechanic_id` equal to the mechanic's `Id` (`sim.Players.TryGet(owner)`, `sim.Content.Factions[faction].MechanicId`).

### 2.1 Step order

| Step (`Simulation.cs` header) | What Tailoring does |
| --- | --- |
| 2 commands | `recast_unit`, `raise_ground`, in (issuer, sequence) order |
| 5 movement | `ISpeedModifier.SpeedMultiplier` (Id `tailoring`, after `cycle`, `economy.carrying` and `momentum` in ordinal order): enemy slow on raised tiles (2.4) |
| 6 combat | `IIncomingHitHook` (C2): Attunement scales damage landing on eligible units and records each landed hit into a buffer |
| 7 economy | (core) a finished recast entry spawns with its stored health fraction (C1) |
| 8 mechanics | `OnTick` after `flooding` and `momentum`: 8.1 apply buffered hits, 8.2 fade, 8.3 drop entries of dead units, 8.4 lower expired raised tiles |
| 11 hash | `WriteHash` (2.6) |

### 2.2 Attunement

**State:** `SortedDictionary<EntityId, AttunementState>`, one entry per unit holding any resistance. Fields: `Resistance`, `SortedDictionary<string, Fix64>` (ordinal keys; fraction of that type's damage removed; each value in (0, `attunement_cap`], a type at 0 is removed); `LastHitTick` (int, ticks, 0 or more). Hit buffer: `SortedDictionary<EntityId, SortedDictionary<string, int>>` (victim, type, count), filled in step 6, emptied at the end of step 8, always empty at hash time.

**Rules:**
1. **Eligible target**, read at each landing hit: a live Tailoring unit that is not a structure target, or any Tailoring unit when `attunement_applies_to_structures` is true. "Structure target" is the core test `CombatSystem.IsStructureTarget` (footprint above 0, or an HQ in state Rooted). So by default buildings, walls, gates and a **Rooted Titan** never gain or use resistance; an **Uprooted** or **Rooting/Uprooting** Titan is a mobile unit and attunes. An entry gathered while uprooted stays when the Titan roots, is not applied while it is Rooted, and fades by rule 5 as usual.
2. **Multiplier** `IncomingDamageMultiplier(sim, target, type)` = `One - Resistance[type]` for an eligible target with that type, else `One`. Read-only; resistance changes only in step 8, so every hit in one tick sees the same value.
3. **Recording** `OnHitLanded(sim, target, type)`: +1 for (target, type) when eligible. Called once per `UnitDamagedEvent` CombatSystem emits, including 0-damage hits; never for quake damage or anything outside `CombatSystem`.
   - **Domes (E2 review, 2 Dec):** a hit a dome absorbs in full emits no damage event and counts nothing; a partly absorbed hit counts one.
4. **Gain (8.1):** buffered victims ascending, still live, types ordinal: `r = Fix64.Min(cap, r + gain * count)`; `LastHitTick = tick`.
5. **Fade (8.2):** each entry, ascending, not hit this tick: `e = tick - LastHitTick`; when `e >= I` and `e % I == 0` (`I` = fade interval in ticks) every type `r = Fix64.Max(0, r - fade)`, zeros removed. At 20 ticks/s a unit last hit on tick t fades on t+200, t+400, ...
6. **Cleanup (8.3):** remove entries whose unit is not live or whose `Resistance` is empty, ascending.
7. **A recast unit starts with no resistance** (new ID; Q-4).

### 2.3 Recasting

D1 gives 15 s and 25 percent; the rest is proposal (Q-2, Q-3) or developer decision (health, time).

- **Station:** a building whose definition ID is in `recast_station_units` (default `["earth.shaping_structure"]`).
- **Command** `RecastUnitCommand(tick, issuer, sequence, EntityId unit, EntityId station, string into)`, script kind `recast_unit` (`unit`, `station`, `into`); codec: unit, station (EntityId), into (string, as `train_unit` writes its definition ID).
- **Rejections, in order:** `unknown_unit` (unit not live); `not_owner` (issuer valid and not the owner); `not_recastable` (not a Tailoring unit, footprint above 0, HQ, worker (`can_gather`) or speed 0); `no_station` (station not live, not the unit owner's, or not in `recast_station_units`); `under_construction` (station); `cannot_recast_into` (`into` not in the owner's faction `units`, equal to the unit's own ID, or a structure, HQ, worker or immobile unit); `missing_prerequisite` (`EconomyRules.FirstMissingRequirement` for `into`); `out_of_range` (edge distance above `recast_range_tiles`: squared centre distance against `(range + both radii)^2`); `queue_full` (station at `max_queue_length`); `insufficient_resources`; then `EconomySystem.RecomputeSupply(sim)` and `supply_cap` (`SupplyUsed - SupplyOf(unit) + SupplyOf(into) > SupplyCap`). The last three follow `train_unit`'s order (`EconomyCommands.cs` 152-167).
- **Price**, per resource k: `fee_k = FloorToInt(FromInt(cost_k(into)) * recasting_cost_fraction)`; `diff_k = recast_pays_cost_difference ? max(0, cost_k(into) - cost_k(unit)) : 0`; `pay_k = fee_k + diff_k`. Nothing back for a cheaper target.
- **Length** in ticks: `L = max(1, SecondsToTicks(recasting_seconds)) + (recast_pays_time_difference ? max(0, BuildTicks(into) - BuildTicks(unit)) : 0)` (`EconomyRules.BuildTicks`).
- **Health fraction:** `h = unit.Health / unit.Definition.MaxHealth` (Fix64, in (0, 1]) read before removal.
- **Apply:** `owner.Spend(pay)`; `UnitRecastEvent`; `sim.RemoveUnit(unit, "recast")` (`UnitRemovedEvent` only, no kill, no credit); `station.EnqueueProduction(into, L, payCommon, payRare, h, Id)` (C1); `RecomputeSupply`.
- **Spawn** (core, C1): when the entry finishes, the new unit's health is set to `Fix64.Max(One, h * newMax)` right after `SpawnUnit`, before `UnitTrainedEvent` (skipped when `h` is One). Stations never have a rally point (`set_rally_point` rejects non-producers, `EconomyCommands.cs` 454), so a recast unit stays on its spawn tile; no core change.
- **Timing:** an entry of L ticks enqueued on tick T finishes on T+L-1 (production counts down in step 7 of tick T, `Unit.cs` 442-447, `EconomySystem.cs` 713-717), and only when a spawn tile is free; otherwise it retries each tick.
- **Cancel** refunds the stored price; the original unit is gone. **Station lost:** entry lost, no refund (as research).
- **Examples** (section 3 costs): Sentinel to Lancer 25 c + 31 r, 300 + 40 = 340 ticks; Lancer to Sentinel 25 c, 300 ticks; Sentinel to Bruiser 56 c, 340 ticks; Sentinel to Siege Beast 275 c + 100 r, 300 + 800 = 1100 ticks.
- **What A1 and A2 leave:** recasting is no longer a free heal and no longer a cheap second factory. Still possible: a dying unit next to a station escapes death (it returns damaged, the enemy gets no kill), and enemy shells in flight at it are dropped (`PendingHitQueue` drops hits whose target is gone; a blast still lands at its fallback point). Q-7 asks whether to add a hit lock; default none.

### 2.4 Raised ground (proposal for D3, D4; Q-5, Q-6)

- **Who:** units in `raise_ground_units` (default `["earth.guardian"]`). `RaiseGroundCommand(tick, issuer, sequence, EntityId caster, FixVec2 target)`, script kind `raise_ground` (`unit`, `x`, `y`), codec as `CastWaveCodec`.
- **Rejections, in order:** `unknown_unit`; `not_owner`; `no_ability` (not a Tailoring unit or not listed); `under_construction`; `out_of_bounds` (`Simulation.IsWithinWorldBounds`); `out_of_range` (centre distance above `raise_range_tiles`, squared); `on_cooldown` (`tick < readyTick`).
- **Apply (step 2):** `c = Terrain.TileOf(target)`; every on-map tile within Chebyshev `raise_radius_tiles` of `c`, ascending index, with `Surface == Dry`, `Blockers == None` and no resource field becomes `Surface = Raised` (`TerrainGrid.SetSurface`) and is stored in `SortedDictionary<int, RaisedTile> _raised` with `Expiry = tick + raiseTicks` and `Team` = the caster owner's team. Height unchanged. Raised tiles are skipped, not refreshed. Then `readyTick[caster] = tick + cooldownTicks` (also when nothing qualified) and `GroundRaisedEvent`.
- **Lowering (8.4):** every `_raised` tile with `Expiry <= tick`, ascending: `SetSurface(Dry)`, remove; one `GroundLoweredEvent` per tick with a count above 0.
- **Effect without water (A3):** the mechanic is an `ISpeedModifier` (as Momentum). `SpeedMultiplier(sim, unit)` returns `raised_enemy_speed_multiplier` when the unit's effective layer is Ground or Water, its owner has a team, and the tile under its centre is in `_raised` with a `Team` that is not the unit's team; else `One`. This works against Skai, Water and in the mirror. It is per unit, not a flow-field cost, so enemies do not path around a patch; own units are unaffected. The terrain key `ground_raised_speed_multiplier` stays 1.0: it applies to every team and enters the shared flow-field costs, so it cannot single out enemies.
- **Water (developer's decision 15 Dec 2026, D1; replaces the earlier rule of lowest neighbour with ties N, E, S, W and loss otherwise, D4):** the flooding mechanic treats a Raised tile as a building footprint (W1): none is accepted while Raised, and its water leaves at the tile's next flood update by `FloodRules.RouteRaised`. The water is routed THROUGH the raised patch (breadth-first search N, E, S, W over contiguous Raised tiles; not through walls, tiles of the team's no-flood mask or tiles holding another team's water) to the patch's outer rim: the outlets are the non-raised tiles next to it that may legally hold the team's water and have room. Outlets are ordered only by (ground height level, tile index), never by search order. The tile's drops go to the outlets of the LOWEST ground level that has room, divided equally (integer division), the remainder handed out one drop at a time in ascending tile index; an outlet never receives more than its room, what it cannot take is divided again among the outlets of that level that still have room by the same rule, and a full level passes the rest to the next higher level. Water is lost, and reported as `FloodWaterRemovedEvent` "displaced_off", only when no outlet can take it. A Raised tile inside its own team's no-flood mask is still routed (the footprint rule is checked before the no-flood rule, as before this decision). Until the update (up to 20 ticks) the tile keeps its water, and `TerrainGrid.SpeedMultiplier` reads water depth before surface (267-275), so the water slow applies then (times the enemy slow, for enemies). Not part of this rule: shoreline evaporation and ownership tracking were claimed with the candidate change but not built, and are not included.
- **Pathing cost:** each raise and each lowering changes `Surface`, which bumps `TerrainGrid.Version` and drops every cached flow field (373-380). With default numbers that is two invalidations per Guardian per 45 s; E5 reports the measured cost (G-6).
- Cooldown state `SortedDictionary<EntityId, int> _raiseReadyTick`, removed when the caster dies (8.3). Query `TryGetRaiseReadyTick(EntityId, out int)`.

### 2.5 Tuning keys (`rts/data/tuning/earth.json`, typed by `Data/Tuning/EarthTuning.cs`)

All added in E1 so later packages move no pin. Comment format as the file uses.

| Key | Unit | Range | Value | Source |
| --- | --- | --- | --- | --- |
| `recasting_seconds` | seconds | 1 to 60 | 15 | Factions / Earth / Recasting (exists) |
| `recasting_cost_fraction` | fraction of cost | 0 to 1 | 0.25 | exists |
| `attunement_gain_per_hit` | fraction per hit | 0 to 0.1 | 0.01 | Factions / Earth / Attunement (exists) |
| `attunement_cap` | fraction | 0 to 1 | 0.30 | exists |
| `attunement_fade_fraction` | fraction per step | 0 to 0.3 | 0.05 | exists |
| `attunement_fade_interval_seconds` | seconds | 1 to 60 | 10 | exists |
| `attunement_applies_to_structures` | boolean | true, false | false | developer, 1 Dec 2026 |
| `recast_station_units` | unit IDs | 0 to 8 buildings (footprint 1) of a `tailoring` faction | `["earth.shaping_structure"]` | D6; placeholder |
| `recast_range_tiles` | tiles, edge to edge | 0.5 to 16 | 3 | placeholder (Q-3) |
| `recast_pays_cost_difference` | boolean | true, false | true | placeholder (Q-2) |
| `recast_pays_time_difference` | boolean | true, false | true | developer, 1 Dec 2026 |
| `raise_ground_units` | unit IDs | 0 to 8 mobile units of a `tailoring` faction | `["earth.guardian"]` | placeholder (Q-6) |
| `raise_range_tiles` | tiles | 1 to 16 | 6 | placeholder |
| `raise_radius_tiles` | tiles, Chebyshev | 0 to 4 | 1 (3 x 3) | placeholder |
| `raise_duration_seconds` | seconds | 1 to 300 | 30 | placeholder |
| `raise_cooldown_seconds` | seconds | 1 to 300 | 45 | placeholder |
| `raised_enemy_speed_multiplier` | multiplier of speed | 0.1 to 1 | 0.6 | placeholder (Q-5) |
| `raise_display_name` | text | 1 to 40 characters | "Raise Ground" | placeholder |
| `raise_description` | text | 1 to 200 characters | "Raises the ground near the target point for a while; enemies cross it slowly and flood water runs off it." | placeholder |

Loader: `DataValidationException` naming file and key. `DataLoader.CheckReferences`: every listed ID exists and belongs to a `tailoring` faction; stations have footprint 1 and no `trains`; raisers have speed above 0. Tick conversions (`max(1, SecondsToTicks(x))`) are derived, not hashed.

### 2.6 State hash

`TailoringMechanic.WriteHash`, in order: Attunement entry count, then per entry ascending: ID, `LastHitTick`, type count, per type ordinal: name, resistance; hit-buffer count (always 0); `_raised` count, then per tile ascending: index, expiry, team; `_raiseReadyTick` count, then per caster ascending: ID, ready tick. Recasting has no mechanic state; the station queue holds it (C1, core-hashed). Update `HashCoverageTests` and the hash-order paragraph of `specs/README.md`.

### 2.7 Events, queries, interactions

**Events** (`TailoringEvents.cs`): `UnitRecastEvent(tick, unit, station, owner, fromId, intoId, paidCommon, paidRare, healthFraction)`, kind `unit_recast`, before the `UnitRemovedEvent`; `GroundRaisedEvent(tick, caster, owner, target, tilesRaised)`, kind `ground_raised`; `GroundLoweredEvent(tick, tilesLowered)`, kind `ground_lowered`. No per-hit event; Unity reads `TryGetAttunement(EntityId, out IReadOnlyDictionary<string, Fix64>)`.

**Interactions:**
- **Flooding:** raised tiles shed and refuse water (2.4, W1). Earth units are ground units: enemy shallow 0.85, deep 0.5 (`flood.json`). Drench hits attune `drench`.
- **Momentum:** independent; outgoing scaling at fire time, Attunement at landing. Both multiply.
- **Statuses and grounding:** Earth has no flyers. A grounded flyer's effective layer is Ground (`CombatSystem.cs` 362, 377), so every Earth weapon that targets ground hits it, the Bruiser included; the Lancer and Sentinel hit it in the air as well. A grounded flyer takes the Lancer's full damage: `air_damage_multiplier` (C3) applies only while the target's effective layer is Air. The Gravity Spire grounds through the existing `grounding_ability`.
- **Cycles:** Windstorm cuts ground ranged range by 1 (Sentinel 5 to 4, Lancer 7 to 6, Siege Beast 9 to 8); Quake damage is outside `CombatSystem` and never attunes; raises need `Blockers == None`, so a quake path never toggles a tile a raise took.
- **Walls:** ordinary core walls and gates; raises skip blocked tiles; structures may be placed on raised tiles, lowering only resets the surface.
- **Fog:** nothing new hidden or revealed; terrain changes are global like floods.
- **Determinism:** no random draws; sorted collections, ordinal strings; hit buffer applied in key order; tiles ascending; all values `Fix64` or int.
- **Reusable by Fire:** C1 and C2 are faction-neutral; Scorching can reuse the 2.4 pattern with `SurfaceState.Scorched`.

---

## 3. Roster (measured in section 4; every number a placeholder unless marked D)

IDs and names are placeholders (`CONCEPT_BRIEF.md`). Fields as existing unit files (`water/grasper.json` pattern; `$doc` names the job, the fight it wins and the one it loses). Changed from revision 1 in bold.

### 3.1 Mobile units (`rts/data/units/earth/`, kind unit, layer ground)

| ID (display) | health | speed t/s | supply | radius t | cost c/r | build s | armour | sight t | weapon: damage, type, range t, cooldown s, hit delay ticks, targets; extras | other keys |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `earth.quarrier` (Quarrier) | 50 | 2.0 | 1 | 0.35 | 50/0 | 12 | light | 8 | 3, kinetic, 0.3, 1.0, 0, G W | `can_gather` |
| `earth.sentinel` (Sentinel) | 100 | 2.2 | 2 | 0.45 | 100/0 | 20 | light | 9 | 8, kinetic, 5, 1.0, 2, G W A | |
| `earth.bruiser` (Bruiser) | **170** | **2.2** | 2 | 0.55 | 125/0 | 22 | armoured | 8 | **12**, blast, 1, 1.2, 0, G W; **`structure_damage_multiplier` 0.5** | |
| `earth.lancer` (Lancer) | **110** (r2.1) | 2.2 | 2 | 0.4 | 100/25 | 22 | light | 10 | **21 (r2.1), blast**, 7, 1.5, 2, **G W A**; **`structure_damage_multiplier` 0.3 (r2.1)**; **`air_damage_multiplier` 0.75 (r2.1, C3: 15.75 against flyers)** | |
| `earth.guardian` (Guardian) | 160 | 2.0 | 3 | 0.6 | 150/40 | 30 | armoured | 9 | 6, kinetic, 3, 1.0, 2, G W | `shield_dome` radius 3, **pool 90, regen delay 5 s, regen 6/s**; `requires` `["earth.guardian_plans"]`; raises ground |
| `earth.siege_beast` (Siege Beast) | **400** | 1.4 | 4 | 1.2 | 300/80 | 60 | armoured | 12 | **45**, blast, 9, **3.5**, 2, G W; `splash_radius_tiles` **0.75**, `structure_damage_multiplier` **0.5** | `requires` `["earth.resonance_vault", "earth.siege_beast_plans"]` |
| `earth.titan` (Titan, HQ) | 2000 | 0.8 | 0 | 1.4 | 0/0 | 60 | armoured | 12 | 10, kinetic, 5, 1.0, 2, G W A | `hq`: `is_hq`, `rooted_armour_type` structure, `uprooted_armour_type` armoured, `worker_unit` `earth.quarrier` (D10: Great Aerie 1500 / 1.5, Grand Shell 1800 / 1.0) |

### 3.2 Buildings (`kind` building, layer ground, `footprint` 1, speed 0, armour structure)

| ID (display) | Job | health | cost c/r | build s | sight | supply | keys |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `earth.quarry_hub` | drop-off | 400 | 100/0 | 20 | 8 | 0 | `is_drop_off` |
| `earth.column_cluster` | supply | 350 | 100/0 | 20 | 8 | 0 | `provides_supply` 8 (Q-13) |
| `earth.forge_ring` | production | 450 | 150/0 | 25 | 8 | 0 | `provides_supply` 8, `trains` sentinel, bruiser, lancer, guardian, siege_beast |
| `earth.shaping_structure` | recasting (D6) | 400 | 150/0 | 30 | 8 | 0 | listed in `recast_station_units` |
| `earth.resonance_vault` | tech | 400 | 150/50 | 30 | 8 | 0 | `researches` `["earth.guardian_plans", "earth.siege_beast_plans"]` |
| `earth.gravity_spire` | static defence, grounds flyers (D5, D6) | 480 (P-009; was 320) | 100/0 | 15 (P-009; was 20) | 9 | 1 | `is_static_defence`; weapon 9 (was 6), kinetic, 8 (was 7), 1.0, 2, G W A, `structure_damage_multiplier` 0.25, `air_damage_multiplier` 2 (P-009 E-lite plus F, approved 4 Dec 2026); `grounding_ability`: `display_name` "Gravity Pull", `description` "Pulls enemy flyers near the target point to the ground for a while.", range 7, radius 2, cooldown 30 (the Downdraft's values; all five keys required, `UnitSchema.cs` 160-168; Q-12) |
| `earth.stone_wall` | wall | 200 | 25/0 | 5 | 3 | 0 | `is_wall` |
| `earth.stone_gate` | gate (not drawn) | 200 | 50/0 | 10 | 3 | 0 | `is_wall`, `is_gate` |

Faction file `rts/data/factions/earth.json`: `id` earth, `display_name` "Earth", `mechanic_id` "tailoring", `hq_unit` `earth.titan`, `units` in table order. Add `"tailoring"` to the `mechanic_id` comment range in all three faction files.

### 3.3 Research (`rts/data/research/earth/`)

| ID | At | Gates | cost c/r | seconds |
| --- | --- | --- | --- | --- |
| `earth.guardian_plans` | Resonance Vault | Guardian | 25/125 | 30 |
| `earth.siege_beast_plans` | Resonance Vault | Siege Beast (also needs the Vault standing) | 25/175 | 45 |

Total 50 c, 300 r, 75 s, equal to both trees (Q-14).

### 3.4 Roles (from the measured tables, 1500 value; the source for `matchups.json` entries in E-M)

| Unit | Role | Wins (measured) | Loses (measured) |
| --- | --- | --- | --- |
| Sentinel | core ranged, hits air | Stormcaller +0.24, Spoutling +0.37; even with Windrunner, Roc | Pummeler -0.56, Shellback, Leviathan, Thunderhead |
| Bruiser | melee holder; walks through domes | Windrunner +0.31, Talon +0.35, Shellback +0.57, Pummeler +0.16 | air (cannot hit it), Brinecaster -0.51, Leviathan |
| Lancer | anti-air specialist and armour-breaking ranged unit (r2.1) | Roc +0.32, Stormcaller +0.26, Pummeler +0.15, Spoutling +0.45; even with Windrunner, Talon, Brinecaster | Shellback -0.69, Leviathan -0.75, Thunderhead -0.49 (Sentinel -0.67) |
| Guardian | support: dome, raises ground | Stormcaller +0.46, Talon +0.29 | Pummeler -0.84 (melee ignores domes), air |
| Siege Beast | capstone artillery | Stormcaller +0.59, Brinecaster +0.52, Pummeler +0.45, most ground +0.2 to +0.3 | Shellback, Leviathan, air |
| Gravity Spire | static defence, grounds flyers on order | not measurable in `--fights` (mobile units only) | |

---

## 4. Measured balance (no Attunement, no Recasting, no raised ground)

### 4.1 Method

`dotnet run --project rts/tools/BalanceHarness -c Release -- --data rts/data --fights --fight-settings <file>` on scratch data equal to section 3 with `mechanic_id` "none" (loads without code), on `main` at `2d12865`. Settings: `fights.json` with `units` pinned to the 11 Skai and Water combat units plus the 5 Earth combat units, compositions `skai_ai_mix`, `water_ai_mix`, `earth_ai_mix` (11 Bruiser, 1 Lancer, 1 Sentinel, worth 1600), one case flat at 750 and 1500. Default sweep seed 20261118; fights are deterministic, so one seed suffices (the revision-1 check found byte-identical margins on two seeds). Margin = Earth's value left minus the enemy's, mean of both seats, range -1 to +1. W/L counts single fights (13 enemies x 2 values x 2 seats = 52; the composition: 26 at 1500). Bold = beyond ±0.35. Nine rounds of scratch variants led here; the losing variants are not kept.

**Revision 2.1 (Lancer rows, `earth_ai_mix` row at 1500, 4.3 Lancer and mix rows):** same tool, settings and default seed on `main` at `c62556a`, scratch data as section 3. `air_damage_multiplier` is not in code yet, so it was emulated: ground and water pairs ran with the Lancer at 21 damage; Roc Rider and Thunderhead pairs ran with a scratch Lancer at 15.75 (21 x 0.75), which is exact because every target in those fights is in the air. Lancer against `skai_ai_mix` (1 or 2 Rocs among ground units) used 21 damage and a scratch Roc Rider with 160 / 0.75 = 213.33 health: the same hits to kill and the same health fractions, so exact while only Lancers shoot (the method reproduced the direct Roc pair to the second decimal). `earth_ai_mix` against `skai_ai_mix` cannot be emulated that way (its Sentinel also hits the Roc), so it is given as the range between the 15.75 run (Lancer too weak on the ground) and the 21 run (too strong in the air). Re-running revision 2's Lancer (17, 95 health) reproduced its Sentinel and mix rows exactly but not every Lancer cell (Roc +0.26 not +0.33, Stormcaller -0.10 not -0.01): the revision 2 Lancer row came from a slightly different variant. Ten Lancer variants were tried (damage 16 to 24, kinetic and blast, health 90 to 110, air damage 14 to 28).

### 4.2 Results, flat 1500 (the rule value)

| Earth \ enemy | Windrunner | Talon | Stormcaller | Roc | Thunderhead | Reef Runner | Pummeler | Shellback | Spoutling | Brinecaster | Leviathan | Skai mix | Water mix | W/L |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Sentinel | -0.05 | -0.14 | +0.24 | -0.05 | **-0.67** | -0.20 | **-0.56** | **-0.97** | **+0.37** | -0.19 | **-0.94** | **-0.39** | **-0.78** | 19/33 |
| Bruiser | +0.31 | +0.35 | -0.05 | **-1.00** | **-1.00** | +0.17 | +0.16 | **+0.57** | +0.22 | **-0.51** | **-0.93** | -0.24 | -0.06 | 26/26 |
| Lancer (r2.1) | -0.04 | +0.07 | +0.26 | +0.32 | **-0.49** | -0.30 | +0.15 | **-0.69** | **+0.45** | +0.08 | **-0.75** | +0.21 | -0.21 | 31/21 |
| Guardian | +0.07 | +0.29 | **+0.46** | **-1.00** | **-1.00** | -0.26 | **-0.84** | **-0.99** | -0.32 | -0.34 | **-0.84** | -0.24 | **-0.92** | 10/42 |
| Siege Beast | +0.23 | +0.23 | **+0.59** | **-1.00** | **-1.00** | +0.29 | **+0.45** | **-1.00** | +0.28 | **+0.52** | **-0.71** | -0.24 | **-0.66** | 28/24 |
| `earth_ai_mix` (r2.1) | **+0.45** | **+0.50** | +0.22 | **-0.67** | **-0.87** | **+0.41** | **+0.38** | **+0.54** | **+0.42** | -0.03 | **-0.86** | +0.27 to +0.28 | -0.23 | 17/9 |

Flat 750 (W/L in the table above covers both values):

| Earth \ enemy | Windrunner | Talon | Stormcaller | Roc | Thunderhead | Reef Runner | Pummeler | Shellback | Spoutling | Brinecaster | Leviathan | Skai mix | Water mix |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Sentinel | +0.29 | +0.01 | **+0.37** | -0.06 | **-0.62** | +0.18 | **-0.55** | **-0.96** | **+0.49** | +0.21 | **-0.86** | +0.14 | **-0.70** |
| Bruiser | +0.30 | +0.25 | +0.12 | **-1.00** | **-1.00** | +0.12 | -0.09 | **+0.65** | +0.24 | **-0.36** | **-0.81** | -0.24 | +0.07 |
| Lancer (r2.1) | +0.03 | -0.07 | +0.34 | +0.26 | **-0.40** | -0.25 | +0.19 | -0.34 | **+0.56** | +0.26 | **-0.64** | +0.21 | +0.16 |
| Guardian | +0.16 | -0.27 | **+0.49** | **-1.00** | **-1.00** | +0.08 | **-0.85** | **-0.95** | -0.32 | -0.23 | **-0.82** | -0.24 | **-0.91** |
| Siege Beast | +0.27 | +0.07 | **+0.59** | **-1.00** | **-1.00** | **+0.38** | +0.12 | **-1.00** | +0.07 | **+0.50** | **-0.58** | -0.24 | **-0.74** |

**Composition (the binding gate).** `earth_ai_mix` (1600) against two sets of `skai_ai_mix` (1630): +0.28 (seats +0.24, +0.32); against two sets of `water_ai_mix` (1580): -0.26 (both seats). Revision 2.1 (one Lancer in the mix): +0.27 to +0.28 against Skai (bounded as 4.1 says) and -0.23 against Water (exact, no flyers), so the mix is unchanged. For scale, `skai_ai_mix` against `water_ai_mix` is -0.68: the two existing mixes are 0.68 apart, so an Earth mix inside ±0.35 of both must sit near the middle. Every tried mix with more than one Sentinel, a Guardian or a Siege Beast scored -0.43 to -0.64 against `water_ai_mix` (Earth's ranged units lose to Shellback domes and Pummelers, as Skai's do); 11 Bruisers are what passes (Q-10).

**Rule 4** (every Earth combat unit wins and loses at least one cross-faction pair): holds for all five. The tool's checks on this data: `rule1_no_immunity` now PASSES (the Lancer targets ground, closing `FightChecks.cs` 194-199); `rule5_two_answers` finds the Lancer as Earth's answer to air (fails only on terrain answers, 0 for every faction); `rule2`, `rule3`, `rule4_every_unit_wins` (Stormcaller), `rule6` and `matchups_agree` already fail on `main` without Earth.

### 4.3 HQ floor (rule 6: a Rooted HQ lives at least 15 s against 30 supply)

| Earth attacker | vs Titan | vs Great Aerie | vs Grand Shell |
| --- | --- | --- | --- |
| 15 Sentinel | 37.5 | 26.6 | 33.3 |
| 15 Bruiser | 22.3 | 16.8 | 20.6 |
| 15 Lancer (r2.1) | 25.5 | 19.5 | 24.3 |
| 10 Guardian | 67.2 | 50.6 | 65.1 |
| 7 Siege Beast | 35.0 | 24.5 | 31.5 |
| `earth_ai_mix` x13 units (r2.1) | 27.4 | 20.3 | 25.2 |

No Earth attacker fails (revision 1: Bruiser 9.8 to 12.7 s, Siege Beast 3 to 6 s). The Rooted Titan fails against Thunderhead x7 (12.6 s), Brinecaster x15 (9.0 s) and Leviathan x7 (3.0 s); those attackers already fail against both existing HQs (8.4, 6.6 and 3.0 s against the Great Aerie), so the cause is the attacker, not an Earth number (the Titan would need about 2400, 3400 and 10000 health). The Titan is the toughest HQ against everything else (Spoutling 69.7 s, Tender 57.8 s).

### 4.4 What could not be brought in range, and why

- **Lancer (revision 2.1, with C3):** ground and water pairs at 1500 now sit at -0.30 to +0.26 (750: -0.34 to +0.34) except Shellback (-0.69), Leviathan (-0.75) and Spoutling (+0.45; +0.56 at 750); the Sentinel shows the same Shellback, Leviathan and Spoutling pattern. Roc +0.32 (both seats won), Thunderhead -0.49 (Sentinel -0.05 and -0.67). The multiplier comes out **below 1**: the ground role needs about 21 damage and 110 health (Reef Runner -0.45 at 20 damage and 95 health), and at that health any air damage above about 15.75 puts the Roc pair over the cap (+0.40 at 16, +0.45 at 18, +0.58 at 20). So the key lets ground damage rise without lifting air damage, rather than raising air damage. The Thunderhead pair cannot reach the band without the Roc pair passing +0.35 (both are armoured flyers; air damage 24 gives Thunderhead +0.12 and Roc +0.64). The Spoutling pair rises and falls with the Reef Runner pair (both light water units), so it was left. `structure_damage_multiplier` drops to 0.3 to keep the HQ floor (at 0.4 the higher damage killed a Rooted Great Aerie in 14.4 s).
- **Guardian against Pummeler (-0.84):** melee ignores domes and the Guardian's gun is 6 damage by design. Without its dome the Guardian loses every pair by -0.68 to -1.00; with revision 1's dome (pool 150, regen 25/s) it beat six small-hit units by +0.79 to +1.00 (confirmed by isolating the dome). The kept dome (90, 5 s, 6/s) sits between.
- **Siege Beast against Stormcaller and Brinecaster (+0.50 to +0.59), Pummeler at 1500 (+0.45):** range 9 against 7 is the designed answer to artillery (1.3 point 3); cutting it further makes it lose most ground pairs. 750 has only 2 Beasts per side, so its rows are coarse.
- **Sentinel against Pummeler (-0.56) and Spoutling (+0.37 to +0.49):** the Talon reads -0.56 and +0.44 and the Windrunner -0.60 and +0.40 in the same pairs: it is the existing ranged-light pattern, left as is.
- **Bruiser against Brinecaster (-0.51):** splash artillery is the melee unit's stated counter; more Bruiser health pushes its Windrunner and Talon pairs over the cap (at 170 health Talon already reads +0.351). Bruiser 165 keeps Talon at +0.31 but moves the composition to -0.34 against Water, so 170 was kept.
- **Layer pairs** (-1.00: Bruiser, Guardian and Siege Beast against flyers) and the noted outliers **Shellback, Leviathan, Thunderhead** are left as they are. Unit-against-enemy-mix pairs are information; the gate is `earth_ai_mix`.

### 4.5 Estimate of Attunement (unbuilt; **not measured**)

Method: f = hits to kill with Attunement / without (gain 0.01, cap 0.30, no fade inside a fight), from each attacker's hit after armour; the margin is moved by the measured slope of a sweep with every Earth unit at 1.2 x health (estimate = m + (m_1.2 - m) / 0.2 x (f - 1)). Linear, ignores splash and focus fire.

| f (1500) | Windrunner | Talon | Stormcaller | Roc | Thunderhead | Reef Runner | Pummeler | Shellback | Spoutling | Brinecaster | Leviathan |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Sentinel | 1.12 | 1.08 | 1.00 | 1.00 | 1.00 | 1.12 | 1.00 | 1.10 | 1.10 | 1.00 | 1.00 |
| Bruiser | 1.26 | 1.17 | 1.14 | 1.06 | 1.00 | 1.26 | 1.11 | 1.13 | 1.12 | 1.00 | 1.00 |
| Lancer | 1.12 | 1.08 | 1.00 | 1.00 | 1.00 | 1.12 | 1.12 | 1.00 | 1.00 | 1.00 | 1.00 |
| Guardian | 1.25 | 1.19 | 1.00 | 1.06 | 1.00 | 1.25 | 1.11 | 1.14 | 1.12 | 1.00 | 1.50 |
| Siege Beast | 1.36 | 1.33 | 1.12 | 1.23 | 1.00 | 1.36 | 1.27 | 1.30 | 1.27 | 1.00 | 1.20 |

Estimated margins that would cross ±0.35: Bruiser against Windrunner +0.52, Talon +0.48, Reef Runner +0.45, Spoutling +0.36; Guardian against Windrunner +0.48, Talon +0.49; Siege Beast against Windrunner +0.61, Talon +0.68, Reef Runner +0.69, Pummeler +0.55, Spoutling +0.47; `earth_ai_mix` against `skai_ai_mix` +0.39 (against `water_ai_mix` -0.01). The Sentinel and Lancer barely move. **Reading:** the section 3 numbers are tuned without Attunement; with it, Earth is likely over the cap against Skai's small kinetic units. E-M re-measures after E2 and is the gate; the levers in order are `attunement_gain_per_hit`, then Bruiser and Siege Beast health (Q-11). (The Guardian's 1.50 against the Leviathan is an artefact: 160 health takes exactly 2 shells.) The Lancer row is revision 2's (95 health) and was not recomputed for 110; it stays near 1.0.

---

## 5. Core changes (faction-neutral)

| ID | Change | Where |
| --- | --- | --- |
| **C1** | **Production queue entries carry their own length, price, health fraction and origin.** `Unit.EnqueueProduction(string id, int ticks, int paidCommon, int paidRare, Fix64 healthFraction, string origin)` replaces the 2-argument method; a private parallel list holds one `ProductionEntry` per queued ID (ticks 1 or more; paid 0 to 100000 each; health fraction in (0, 1]; origin "" for `train_unit` and research, otherwise the enqueuing mechanic's `Id`). `train_unit` and research pass `(BuildTicks or QueueEntryTicks, definition cost, One, "")`. `FinishProductionHead()` takes no argument and starts the next entry with its stored ticks (call sites `EconomySystem.cs` 721-750, `EconomyCommands.cs` 393). `cancel_production` refunds the stored paid amounts. On spawn, a fraction below One sets health to `Fix64.Max(One, fraction x MaxHealth)` before `UnitTrainedEvent`. `UnitTrainedEvent` and `ProductionCancelledEvent` gain `string Origin` (the entry's). Public read-only `Unit.ProductionEntries` (`IReadOnlyList<ProductionEntry>`: `Ticks`, `PaidCommon`, `PaidRare`, `HealthFraction`, `Origin`) for hosts and tools. `Unit.WriteHash` writes, after each queued ID: ticks, paid common, paid rare, health fraction, origin. | `Units/Unit.cs`, `Units/ProductionEntry.cs` (new), `Economy/EconomySystem.cs`, `Commands/EconomyCommands.cs`, `Events/EconomyEvents.cs` |
| **C2** | **`IIncomingHitHook`**, the victim-side twin of `IDamageModifier`: `string Id`; `Fix64 IncomingDamageMultiplier(Simulation, Unit target, string damageType)` (read-only, clamped to 0 or more); `void OnHitLanded(Simulation, Unit target, string damageType)` (writes only the hook owner's buffer). `Simulation.RegisterIncomingHitHook` (only in `OnMatchStart`, sorted by `Id`, duplicate throws); `IncomingHitHooks`; `ComputeHash` writes count and Ids after the speed modifiers. Two sites in `CombatSystem`: `Land()` (483-490 and 551-586, both the immediate and the due delayed hit) and `Blast()` (593-662, each victim): multiply the damage left after dome absorption by each hook in ascending `Id`, then the invulnerability check, `SetHealth`, `UnitDamagedEvent`, then `OnHitLanded` per hook. `PendingHit` gains `DamageType` (string, set at fire time), written by `PendingHitQueue.WriteHash`. Update the `CombatSystem.cs` header and step 6 of `Simulation.cs`. | `Combat/IIncomingHitHook.cs` (new), `Combat/CombatSystem.cs`, `Combat/PendingHit.cs`, `Combat/PendingHitQueue.cs`, `Simulation.cs` |
| **C3** | **Weapon key `air_damage_multiplier`** (r2.1, Q-8). Optional weapon key; Fix64; range 0.1 to 4 (`WeaponDefinition.MinAirDamageMultiplier`, `MaxAirDamageMultiplier`, as the structure pair at 55-58); `Fix64.One` when absent. It multiplies a hit's damage when the target's effective layer is Air, read at the moment `structure_damage_multiplier` already reads its target state: see the rule below. Weapons carry it, not units, so any faction may use it; only the Lancer sets it. | `Data/UnitSchema.cs`, `Units/WeaponDefinition.cs`, `Combat/CombatSystem.cs`, `Simulation.cs` header |

**C3 rule** (the builder implements exactly this):
1. **Primary hit, at fire time** (`CombatSystem.Fire`, 438-446): `damage = weapon.Damage x table(type, target.ArmourType)`, then x `StructureDamageMultiplier` when `IsStructureTarget(target)`, then **x `AirDamageMultiplier` when `target.EffectiveLayer == MovementLayer.Air`**, then x uphill (air targets are exempt from uphill, so the two never meet), then x each `IDamageModifier` in ascending Id (Momentum), then dome absorption at fire time. Damage is fixed at fire time as today: a flyer grounded between firing and landing still takes the air-scaled damage, and a grounded flyer that lifts off before landing takes full damage. Both apply to an Air structure target if one ever exists. Multiply only when the target is in the air **and** the factor is not One (the same guard in every site of this rule, including item 5), so every existing weapon's damage is bit-identical.
2. **Blast victims, at landing** (`CombatSystem.Blast`, 632-637): each victim's damage is `hit.SplashDamage x table(type, v.ArmourType)`, x `StructureDamageMultiplier` if it is a structure target, then **x `AirDamageMultiplier` when `v.EffectiveLayer == Air` at landing** (the layer `Blast` already reads for the layer mask at 613), then domes. `splashBase` is computed from `weapon.Damage` as today, so the primary's multiplier never reaches the blast; in a mixed-layer blast each victim gets its own. The weapon is read from the catalogue through `hit.SourceDefinitionId`, so `PendingHit` gains no field and the per-tick state hash does not change.
3. **After those:** the C2 incoming-hit hooks (Attunement) multiply what is left after the domes at landing, then the Last Stand check, `SetHealth`, `UnitDamagedEvent`. Full order: table, structure, air, uphill, outgoing modifiers, domes, incoming hooks, invulnerability.
4. **Loader and digest:** `UnitSchema` adds the key to the weapon's `RejectUnknownKeys` list (79) and parses it like `structure_damage_multiplier` (133-134); out of range throws `DataValidationException` naming the file and `air_damage_multiplier`. `WeaponDefinition` gains the constructor parameter, the property (`/// <summary>` with unit "multiplier of damage", range 0.1 to 4, default 1) and the range check, and `WriteHash` writes it **after `CanTargetAirOnWater`**. The digest writes the parsed value, so an absent key and an explicit 1 give the same digest, but adding the field changes every content digest once even though no shipped weapon except the Lancer sets it. Those pins move in E1's one digest re-pin. Comment line for the Lancer file: `// Damage multiplier against targets whose effective layer is Air. Unit: multiplier. Range: 0.1 to 4 (1 when absent). Source: earth_faction.md 4.4 (r2.1); placeholder.`
5. **Readers of weapon damage outside `Rts.Sim`** must apply the key (static definition layer, since they model no grounding): `src/Ai/FightPredictor.cs` `Dps` (295-306; `AverageDps`, `KitedAverageDps`, `ReachOf`, `AiCounter.cs` 100-106 and `PredictRunner` all go through it): x `AirDamageMultiplier` when `target.Layer == Air`, after the table factor. `src/Ai/FightSim.cs` `Fire` (970, primary, when `target.Layer == Air`) and its splash loop (1041, per victim). Nothing else changes: the `--fights` and `--hq-floor` runs use the real `Simulation`; `tools/BalanceHarness/ResponseChecks.cs` `Multiplier` (264-271) ranks answers by armour type only and `FightChecks.Rule2MultiplierBand` lints `combat.json` only; both stay as they are (the key is range-checked by the loader instead). Add one sentence to the `FightPredictor.cs` and `FightSim.cs` headers: the air multiplier is read from the definition layer, so a grounded flyer is still scaled there. **Correction (E1 review, 2 Dec):** `FightSim` does model drench grounding, so it uses the effective layer as `CombatSystem` does and a grounded flyer is not scaled; only `FightPredictor.Dps` uses the definition layer.

Outside the core:
- **W1** (E5, Water mechanic): where `FloodingMechanic` fills `field.Footprint[i]` from tile blockers, also set it for `Surface == Raised`.
- **Loader:** `EarthTuning` gains the 2.5 keys (existing faction-tuning-in-core debt); the only unit-schema change is C3.
- **Harness** (E3): `SummaryObserver` and `GameTrace` charge each `UnitRecastEvent`'s paid amounts as spend (a cancel's refund, now the stored price, then nets to zero) and treat `UnitTrainedEvent` with a non-empty `Origin` as a recast, not a trained unit (`SummaryObserver.cs` 218-246, 419, 421; `GameTrace.cs` 161-193, 288-292); `UnitRemovedEvent` reason `recast` is not a loss.
- **AI intel** (E3): `SkirmishAiController` drops an enemy on any `UnitRemovedEvent`, not only `UnitKilledEvent` (183-195), so a recast enemy is not counted twice.
- **Campaign** (E3): `ConditionEvaluator` counts only `UnitTrainedEvent` with an empty `Origin` (188).

---

## 6. Build packages, in order

Every Sim package: Sonnet builder, then the `sim-reviewer` before merge. Default set-up: `TestWorld.StartedEconomy()` (20 ticks/s), shipped tuning, test-local catalogs. "Fold" means the expected `Fix64` is computed in the test by the same operations in the same order.

### E1: C1, C2, C3, all Earth data, mechanic shell (one re-pin)

Scope: C1, C2, C3 (with the `src/Ai` readers of C3 item 5); the unit, research and faction files of section 3 and every `earth.json` key of 2.5 with comments; `TailoringMechanic` registered (`Id` "tailoring", empty `OnTick`, `WriteHash` writing the four counts); 2.5 loader cross-checks; `rts/data/scripts/earth_smoke.json` (player 1 `earth`, trains Sentinels and Bruisers). Pin explicit Skai and Water unit lists (the 11 combat units of 4.1) and no Earth composition in `scripts/fights/fights.json`, `heldout.json`, `heldout2.json` and `roster_numbers_1.json` (`"units": []` selects every combat unit, `FightSettings.cs` 403-412). Every content-digest pin moves once here.

Tests (`Sim.Tests/Earth/EarthDataTests.cs`, `Combat/IncomingHitHookTests.cs`, `Economy/QueueEntryTests.cs`):
- E1-1 Data loads; `earth` has `mechanic_id` "tailoring", `hq_unit` `earth.titan`, 15 units; research totals 50 c, 300 r, 75 s, equal to Skai's and Water's.
- E1-2 Each cross-check rejects a bad value naming file and key (station with `trains`; raiser with speed 0; unknown ID; ID of a non-Tailoring faction).
- E1-3 C1: train then cancel refunds the definition cost (unchanged). Entries A (100 ticks, paid 25/6) and B (50 ticks) enqueued on tick T: A spawns on T+99, B on T+149; cancelling A refunds 25/6. An entry with fraction 0.5 for a 100-health unit spawns at 50; with 0.001, at 1. `UnitTrainedEvent.Origin` equals the entry's.
- E1-4 C2: a test hook returning 0.5 for "kinetic": kinetic 10 on light removes 5; blast unchanged; a delayed hit uses the multiplier at landing; each blast victim multiplied; `OnHitLanded` once per `UnitDamagedEvent`, in event order, with the weapon's type, including a 0-damage hit on an invulnerable HQ (test sets `last_stand_enabled` true; `hq.json` ships false).
- E1-5 Registration outside `OnMatchStart` throws; duplicate Id throws; two hooks multiply in ordinal Id order.
- E1-6 Hash coverage: hook Ids, each `ProductionEntry` field, `PendingHit.DamageType` each change the hash (update `HashCoverageTests.cs` 97 to the 6-argument call).
- E1-7 Gravity Spire: a complete Spire given `cast_grounding` at a Roc 5 tiles away grounds it for 80 ticks, then cooldown 600 ticks; a Lancer then hits the grounded Roc (layer Ground) for 21 (blast on armoured 1.0, no air multiplier), and the same Lancer shot at an airborne Roc removes 15.75 (`21 x 1.0 x 0.75`, fold).
- E1-8 Skai and Water play unchanged except hashes: the `aggressive_s5` trace ends on the same tick; `--fights` with each pinned settings file gives records identical to `main` ignoring `seed` and `state_hash`, and `hq_floor.jsonl` identical except added lines naming `earth.` (every faction with an HQ is in the floor trials, `FightCoordinator.cs` 84-102); `earth_smoke.json` runs twice to one pinned hash.
- C3 tests (`Combat/AirDamageMultiplierTests.cs`, `Ai/FightPredictorTests.cs`, `Ai/FightSimTests.cs`). Set-up: `CombatRig` (weapon 12 blast, delay 0; shipped table: blast 0.75 / 1.0 / 1.25 on light / armoured / structure) with `air_damage_multiplier` 0.5 added by test edit, unless stated:
  - E1-9 **Absent key:** every shipped Skai and Water weapon loads with `AirDamageMultiplier` One; a data set with the key absent and the same set with `"air_damage_multiplier": 1` on every weapon give the same `ComputeDigest`; changing one weapon to 0.5 changes it. Every existing combat, statuses, splash and AI test passes unchanged except the digest-driven pins of this package (E1-8 is the match-level form of this test).
  - E1-10 **Loader:** 0.09 and 4.01 are rejected with a message naming the file and `air_damage_multiplier`; 0.1 and 4 load; an unknown neighbour key is still rejected.
  - E1-11 **Primary at fire time:** against an armoured flyer the hit removes 6 (`12 x 1.0 x 0.5`); armoured ground unit 12; light flyer 4.5 (`12 x 0.75 x 0.5`, fold). With `hit_delay_ticks` 2: a flyer grounded (the way the statuses tests ground one) on the tick between fire and landing still loses 6; a unit grounded at fire time and airborne at landing loses 12.
  - E1-12 **Blast with mixed layers** (radius 1.5, the weapon targets G W A, `splash_damage_fraction` 0.5 shipped): primary an armoured ground unit loses 12; an armoured flyer inside the radius loses 3 (`6 x 1.0 x 0.5`), an armoured ground victim 6, a light ground victim 4.5. With an armoured flyer as primary (loses 6), the light ground victim still loses 4.5 (the primary's multiplier does not reach the blast). A flyer grounded between fire and landing (delay 2) is a ground victim at landing: 6.
  - E1-13 **Order:** with a test `IDamageModifier` returning 1.2, the flyer loses `12 x 1.0 x 0.5 x 1.2` (fold, in that order); an allied dome (pool 100) covering the flyer absorbs that amount, not 12 x 1.2; with a C2 test hook returning 0.5 for blast and no dome, the flyer loses `12 x 1.0 x 0.5 x 0.5` (fold).
  - E1-14 **AI readers:** `FightPredictor.Dps` of the rig weapon (cooldown 1 s) is 6 against an armoured flyer definition and 12 against an armoured ground one; a 1-against-1 `FightSim` shot at the flyer removes 6; with the key absent every existing `FightPredictorTests` and `FightSimTests` pin is unchanged.
- Re-pins as in `roster_numbers_2.md` (smoke, economy_smoke, traces, `V2ReferenceHash`, `S3SelfTraceHash`, ablation hashes, `tutorial_01`), each explained; `HANDOFF_UNITY.md` and `STATUS.md` pins updated.

### E2: Attunement

Scope: 2.2, 2.6 (Attunement part), hook registration, `TryGetAttunement`. Set-up: Earth victim (light, 100 health) and an enemy shooter (kinetic 10, cooldown 1 s, range 5, no hit delay) unless stated.
- A-1 Fade interval 200 ticks at 20 tps, 300 at 30 tps.
- A-2 First hit removes 10; resistance then 0.01; the next removes `10 * (1 - 0.01)` (fold).
- A-3 Thirty-one hits a second apart (victim 1000 health): resistance after hits 30 and 31 is `Min(cap, fold)`; hit 32 removes 7.
- A-4 Three shooters on one tick: each removes 10; resistance after the step 0.03.
- A-5 Blast hits add only `blast`; kinetic damage ignores blast resistance.
- A-6 Fade: last hit on t at 0.30: 0.30 at the end of t+199, 0.25 at t+200, 0.20 at t+400, entry gone at t+1200; a hit at t+300 moves the next fade to t+500.
- A-7 Each splash victim gains one hit.
- A-8 Non-Tailoring victim: no entry. Building victim: no entry with the switch false (shipped), an entry with true. Titan: Uprooted gains; Rooted neither gains nor applies its kept entry, which still fades; uprooting again applies what is left.
- A-9 Quake damage gives no entry.
- A-10 Two runs equal at every hash tick; one extra hit changes the next hash; buffer count written is 0.

### E3: Recasting, harness, AI intel, campaign

Scope: 2.3, `RecastUnit*`, codec, script kind, `UnitRecastEvent`, the harness, AI-intel and campaign items of section 5. Set-up: Earth player with 1000 c, 500 r, a complete Shaping Structure at (10.5, 10.5) with free tiles around it, a Sentinel at (12.5, 10.5).
- R-1 Sentinel (60 of 100 health) into Lancer on tick T: pays 25 c, 31 r; `unit_recast` then `UnitRemovedEvent` reason "recast", no `UnitKilledEvent`; the entry holds `earth.lancer`, 340 ticks, paid 25/31, fraction 0.6, origin "tailoring"; a Lancer appears on T+339 with 66 health (`0.6 x 110`), a `UnitTrainedEvent` with origin "tailoring", and no move order.
- R-2 Each rejection of 2.3, one test each, in order (two failing conditions give the earlier reason; `insufficient_resources` before `supply_cap`).
- R-3 Prices and lengths: Lancer to Sentinel 25/0, 300 ticks; Sentinel to Bruiser 56/0, 340; Bruiser to Sentinel 25/0, 300; with both switches false, Sentinel to Bruiser 31/0, 300.
- R-4 Cancel refunds 25/31 and supply drops back; the Sentinel does not return. Station destroyed mid-recast: no refund, no unit.
- R-5 Supply: player granted `earth.guardian_plans` first; at cap, Sentinel (2) into Guardian (3) is `supply_cap`, into Lancer (2) accepted; `SupplyUsed` after acceptance equals before.
- R-6 Siege Beast without plans: `missing_prerequisite`; a sixth recast: `queue_full`.
- R-7 Codec round trip; unknown script keys rejected; a replay of a recast match gives `REPLAY OK`.
- R-8 Harness: a scripted game with one recast: no loss in `GameTrace` or the ledger, spend includes 25/31, trained count excludes the Lancer; with the recast cancelled, net spend 0.
- R-9 AI intel: after an enemy recast the AI's known-enemy count is unchanged once the new unit is seen. Campaign: a "train N units" condition does not count the recast.
- R-10 Two runs equal; recasting one tick later changes the next hash.

### E4: AI plan and harness cells (no Sim change)

Scope: an `earth` plan in `rts/data/ai/aggressive_s5.json` only (worker `earth.quarrier`, scout `earth.sentinel`, supply `earth.column_cluster`, drop-off `earth.quarry_hub`; build order Forge Ring at 0, Column Cluster at 6, second Forge Ring at 12, Column Cluster at 16; composition Bruiser 55, Sentinel 5, Lancer 5, Guardian 0, Siege Beast 0, the measured `earth_ai_mix` ratio; opening `earth_standard` weight 1; all placeholders, Q-10); matchups `earth_vs_skai`, `earth_vs_water`, `earth_vs_earth` in `tuning/harness_batch.json`. The AI never recasts or raises ground. `aggressive_s5.json` has `use_casts: false` (318), so the Spire never grounds flyers in AI games; Earth's anti-air there is Lancer, Sentinel, Titan and Spire guns only.
- AI-1 `aggressive_s5` Skai-versus-Water trace hash and end tick unchanged.
- AI-2 `earth_vs_skai` and `earth_vs_water` on `prototype_1v1` end decided within the time limit with fewer than 1 rejected command per 10 issued.
- AI-3 The batch report shows `earth_vs_water` median length as PASS or FAIL, not DEFERRED.

### E5: raised ground

Scope: 2.4, W1, `RaiseGround*`, codec, script kind, events, speed modifier, `TryGetRaiseReadyTick`. Flat 32 x 32 map, Guardian at (5.5, 5.5):
- G-1 Raise at (8.5, 5.5): the 9 tiles around (8, 5) become Raised with the caster's team; `ground_raised` with 9; Dry again on tick +600 with one `ground_lowered` of 9; cooldown until +900.
- G-2 A tile with a wall, footprint, gate, resource field or already Raised is skipped and not counted.
- G-3 Enemy ground unit on a raised tile moves at `0.6 x` its speed (fold through `MovementSystem.StepLength`); an own unit and an enemy flyer at full speed; holds with no Water player in the match.
- G-4 Water (flooding set-up, shallow water on the patch; changed by the developer's decision 15 Dec 2026, D1): the raised tiles keep their water until the next flood update, then hold 0 with the water routed through the patch to its rim and split over the outlets of the lowest ground level (ties by tile index, remainder in ascending index); with room on the rim nothing is lost and no `FloodWaterRemovedEvent` is reported; `FloodWaterRemovedEvent` "displaced_off" reports only the drops no outlet could take (`FloodRoutingTests`); no water enters while Raised; a wave adds none.
- G-5 Rejections in order (`no_ability` for a Sentinel; `out_of_range` at 6.1 tiles).
- G-6 Codec, script, replay round trip; determinism and hash as R-10; the report states flow-field rebuilds per raise in a 60 s skirmish (measured, information).

### E-M: measurement (no code; report `rts/docs/reports/earth_first/`)

Settings `rts/data/scripts/fights/earth_faction.json` (outside the digest): units as 4.1, the three compositions of 4.1, flat 750, 1500 and 1200 (held out). Run after E2, so Attunement is on. Bars, fixed before the run:

| ID | Pass when |
| --- | --- |
| EB-1 | Lancer against Roc at 1500: Earth wins both seats, mean +0.10 to +0.35 (r2.1: +0.32 without Attunement, emulated, both seats won; f 1.0) |
| EB-2 | Bruiser against Pummeler at 1500: mean -0.10 to +0.35 (measured +0.16, estimate +0.29) |
| EB-3 | Pummeler beats the Sentinel in both seats at 1500 |
| EB-4 | Rule 4 holds for all five Earth combat units at 1500 |
| EB-5 | `earth_ai_mix` against two sets of each existing mix at 1500: mean -0.35 to +0.35 (measured +0.28 and -0.26; estimate +0.39 and -0.01) |
| EB-6 | No Earth attacker kills a Rooted HQ in under 15 s; the Rooted Titan fails only against attackers that also fail against the Great Aerie |

One revision round (numbers only, Q-11 levers, a new held-out value), then the developer decides. Then the AI cells, **information, not a gate**: `--balance --profile aggressive_s5 --maps prototype_1v1 --matchups earth_vs_skai,earth_vs_water --games 72` and `earth_vs_earth --games 24`, a base seed the builder confirms appears in no file on any `origin` branch (never 20261128, 20261219 or 20261223). Reading rule, stated before the run: Skai wins at least 60 of 72 against Earth reads as general (mobility and the kite favour Skai against any slower faction); at most 40 reads as Water-specific; between is inconclusive. Caveats: the plan is untuned and Bruiser-led (kitable, 1.3), and with `use_casts` off the Spire never grounds, so a Skai air win may be the plan, not the faction.

**Kiting (Q-10, accepted by the coordinator 2 Dec).** The Bruiser-led composition is the first build. `--fights` has no kiting, so the cost of kiting to a melee-heavy army is unmeasured; these first AI games are the check. If Earth is overrun by kiting units (Windrunner, Talon, Reef Runner, Spoutling, Stormcaller, Brinecaster; 1.3), the composition is revisited before any unit number changes.

### E-U: hand-off to the PC session (after E1 to E5)

1. Earth in the skirmish faction list; cubes until models exist.
2. Command card: a Recast group on selected recastable units with a station in range (`into` options with price and length from 2.3; disabled with the rejection reason otherwise); the station's queue bar reads `Unit.ProductionEntries[0].Ticks` instead of `EconomyRules.QueueEntryTicks(queue[0])` (`CommandCard.cs` 550); `unit_recast` plays a dissolve, not a death; no rally-point button on a station.
3. Attunement: one small bar per damage type from `TryGetAttunement`, only for units the local team sees.
4. Raise Ground: point targeting like the wave (`raise_display_name`, `raise_description`, cooldown from `TryGetRaiseReadyTick`); draw Raised tiles on `TerrainChangedEvent`.
5. Gravity Spire: the existing `cast_grounding` input with a structure selected.
6. `RejectionTexts.cs`: `not_recastable` "This unit cannot be recast", `no_station` "Needs a Shaping Structure", `cannot_recast_into` "Cannot recast into that".
7. Repeat the Unity-versus-headless hash check after E1.
8. `air_damage_multiplier` (C3): no Unity script shows weapon damage today (`SelectionController.cs` is the only weapon reader). When a unit tooltip or panel shows damage, show the air value as well when the key is not 1 (Lancer: "21, 15.75 against flyers"), read from `WeaponDefinition.AirDamageMultiplier`; never compute it in Unity from a constant.

### E-A: art (nothing generated without the developer's say)

Approved: sentinel, bruiser, Titan (both states), seven buildings; round 22 (worker, lancer, guardian, siege beast) awaits marks; the gate is not drawn. Needed after approval (trial-2 pipeline): model sheets and Tripo3D models for 6 units, the Titan in 2 states, 8 buildings, rigging for 6 units. The Lancer now also fires at ground targets, which may affect its pose sheet. Ask first (Q-15).

---

## 7. Questions for the developer (defaults in force until you reply)

Closed on 1 Dec 2026: revision 1's Q-3 (recast keeps health: yes, 2.3), Q-5 (structures attune: no, Rooted HQ no, Uprooted Titan yes, 2.2), Q-11 (Lancer air-only: no, it hits ground, 3.1). On 2 Dec the developer delegated the rest to the coordinator: Q-8 and Q-10 are answered, every other row except Q-1 and Q-15 runs on its default, and the builder does not wait for any of them.

| # | Question | Default (status) |
| --- | --- | --- |
| Q-1 | The doc's Earth section is not in the repository (1.1). Paste it into `rts/docs`, or confirm the proposals? | **Open for the developer.** Build on this spec; revise when the text arrives. |
| Q-2 | "25% of cost" of which unit, and may a cheap unit become an expensive one for 25 percent? | **Default in force (coordinator, 2 Dec).** 25 percent of the target's cost plus any upward difference; nothing back (`recast_pays_cost_difference` true). |
| Q-3 | Walk in or stand near the station? How many at once? | **Default in force (coordinator, 2 Dec).** Within 3 tiles; up to 5 queued per station, one at a time. |
| Q-4 | What resets the fade ("out of combat")? Does a recast keep Attunement? | **Default in force (coordinator, 2 Dec).** Only being hit resets it; a recast unit starts at 0. |
| Q-5 | Raised ground's own effect: enemy slow on the patch (2.4), or the uphill rule (enemy ranged hits on units standing on Raised tiles x0.75, a core change to `CombatSystem.IsUphill`)? | **Default in force (coordinator, 2 Dec).** Enemy slow, 0.6, through the mechanic's speed modifier; no core change. |
| Q-6 | Who raises ground, how big, how long, does height change? | **Default in force (coordinator, 2 Dec).** Guardian, 3 x 3 within 6 tiles, 30 s, cooldown 45 s, height unchanged (a height change would cut the patch off: steps need a ramp, `TerrainGrid.cs` 202-208). |
| Q-7 | Recast as an escape: a dying unit at a station saves its value and denies the kill. Add a lock (no recast within N s of being hit, read from Attunement's `LastHitTick`)? | **Default in force (coordinator, 2 Dec).** No lock; A1 already returns it damaged and it must stand at the station. |
| Q-8 | Add a faction-neutral weapon key `air_damage_multiplier` (fraction 0.1 to 4, default 1, applied when the target's effective layer is Air) so the Lancer can be strong against air and fair against ground? | **Answered yes (coordinator, 2 Dec):** C3 in section 5, used by the Lancer at 0.75 (3.1, 4.4). Was: Not added; the Lancer uses blast (4.4). |
| Q-9 | The Siege Beast needs `structure_damage_multiplier` 0.5 to keep the 15 s HQ floor (7 of them killed a Rooted HQ in 3 to 6 s at 1.5). Keep the name "Siege Beast" for what is now anti-army artillery, or relax the floor for capstones? | **Default in force (coordinator, 2 Dec).** Keep 0.5 and the floor; rename at the end with the other placeholders. |
| Q-10 | The only measured mix inside ±0.35 of both existing mixes is 11 Bruisers, 1 Lancer, 1 Sentinel; the AI composition then never builds Guardians or Siege Beasts. Accept for the first AI plan? | **Accepted (coordinator, 2 Dec)** for the first build; kiting is checked by the first AI games (E-M) and, if Earth is overrun by it, the composition is revisited before any number changes. Was: Yes; revisit when the AI gets counter-composition for Earth. |
| Q-11 | Tune for Attunement now (the 4.5 estimate says Earth would pass the cap against Skai's small units) or after E2 measures it? | **Default in force (coordinator, 2 Dec).** After E2; levers in order `attunement_gain_per_hit`, then Bruiser and Siege Beast health. |
| Q-12 | Does the Gravity Spire ground flyers by itself or on order? | **Default in force (coordinator, 2 Dec).** On order (`cast_grounding`); automatic needs a core rule. |
| Q-13 | Supply: Column Cluster plus supply on the Forge Ring, or producers only as Skai and Water? | **Default in force (coordinator, 2 Dec).** Both give 8. |
| Q-14 | Which unit does the mid research item gate? | **Default in force (coordinator, 2 Dec).** The Guardian. |
| Q-15 | Approve concept round 22 and the 3D model budget (E-A; 470 Tripo credits left on 18 Nov)? | **Open for the developer.** No generation until you say. |

Not done here: fights with Attunement, Recasting, raised ground or the Spire's grounding (unbuilt or not in `--fights`); kiting (no variant in `--fights`); Earth mirror fights; terrain cases (revision 1's check found them dominated by seat); army values other than 750 and 1500; any AI game. Revision 2.1 did not run `air_damage_multiplier` in code (emulated, 4.1), re-measure the Guardian, Bruiser, Siege Beast or Sentinel rows (no number of theirs changed), recompute the 4.5 Lancer row, or include the Gravity Spire in its scratch data (so its `rule1_no_immunity` reading is not comparable).
