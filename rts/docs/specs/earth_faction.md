<!-- rts/docs/specs/earth_faction.md -->
<!-- Build spec for the Earth faction (Phase 4): identity from the design material the repository holds, the Tailoring mechanic (Attunement, Recasting, and raised ground) as an IFactionMechanic plug-in with ID "tailoring", the roster in the existing unit-data fields, paper fight arithmetic against Water and Skai, two small faction-neutral core hooks, build packages E1 to E5 with acceptance tests, the measurement plan, the PC-session and art hand-offs, and the open questions with defaults. Every number not given by the design doc is a placeholder. Part of rts/docs/specs (index: README.md); built by Sonnet builders, each Sim package reviewed by the sim-reviewer. -->
# Spec: the Earth faction (mechanic ID `tailoring`)

Written 30 Nov 2026 by the designer against `main` at `bf048b6`. Fire (Phase 6) will read this spec; section 2.7 lists what it can reuse.

**Ground rules.** Data-driven: every number is in `rts/data` (unit files, `tuning/earth.json`), and every number the design doc does not give is marked **placeholder**. The core never names Earth: the mechanic compares against its own ID through the owner's faction `mechanic_id`, as Momentum does (`momentum.md` 2). Determinism: `Fix64` and integers only, sorted-ID iteration, no random draws, a stated order for every loop.

---

## 1. Identity and how it plays

### 1.1 What the repository holds of the design doc

The Game Design Proposal (26 Oct 2026, updated 16 Nov) is a Claude Doc outside the repository. Its Earth section is **not** in the repository. These are the only Earth statements I could find, each with where it is quoted:

| # | Statement | Where the repository quotes it |
| --- | --- | --- |
| D1 | The signature mechanic is **Tailoring**, which includes **Recasting**: "Recasting takes 15 s, for 25% of cost." | `src/Sim/Factions/Earth/README.md`; `data/tuning/earth.json` (`recasting_seconds` 15, `recasting_cost_fraction` 0.25, Source "Factions / Earth / Recasting") |
| D2 | **Attunement**: "+1% per hit, capped at 30%, fading by 5% every 10 s"; resistance is per damage type ("Resistance to a damage type gained each time the unit is hit by that type"); fading happens "while out of combat". | same two files (Source "Factions / Earth / Attunement") |
| D3 | The map is a weapon: "Skai fly over it, water floods it, earth raises it, and later fire scorches it." | `decisions/ADR-006-terrain-model.md` |
| D4 | "When earth raises ground under water, the water moves to the lowest neighbouring tiles in a fixed order." | `specs/flooding.md` 1, quoting "Flood limits" |
| D5 | Grounded is shared: "Every faction can force flyers to land." Sources: Spoutling Drench, **Gravity Spire**, Stormcaller Downdraft. | `specs/statuses.md` 1 |
| D6 | The **Shaping structure** (where units are recast) and the **Gravity Spire** (static defence that grounds flyers) are named in the design doc. | `art/CONCEPT_BRIEF.md`, "Earth buildings (round 18)" |
| D7 | Balance philosophy: "the median water versus earth match lasts at most 1500 s". | `specs/balance_harness.md`; `data/tuning/harness.json` |
| D8 | Phase 4 "Earth update": "Earth, Tailoring, three new matchups." | `archive/2026-11-16-duplicate-build/DEVELOPMENT_PLAN_revision_2.md` (archived; plan wording) |
| D9 | Art direction: "Stone constructs held together by energy: levitating columns, gravity fields"; silhouette "Heavy, built from hexagons, uneven outlines"; developer: "Earth units are living constructs with bodies, heads and limbs." | `art/CONCEPT_BRIEF.md` (palette table; notes on round 18) |
| D10 | The Titan HQ is "the slowest and toughest headquarters in the game." | `art/concept/round18/shots.json` (an art prompt; presumably paraphrasing the doc, **not verified**) |
| D11 | Approved Earth art: sentinel, bruiser, titan (round 10); Titan HQ Uprooted and Rooted (round 20); seven buildings (round 20). Round 22's worker, anti-air lancer, support guardian with a hex shield, and capstone siege beast is **awaiting the developer's marks**. | `art/CONCEPT_BRIEF.md` |

Everything below that is not in this table is **my proposal**, flagged as such, with a question in section 7.

### 1.2 How Earth plays (proposal built on D1 to D11)

- **Slow, heavy, hard to wear down.** Stone constructs (D9), the slowest and toughest HQ (D10). Earth's mobile units move at 1.4 to 2.2 tiles/s against Skai's 2.0 to 4.0 and Water's dry 1.3 to 3.5. Earth does not out-run anyone; it out-lasts.
- **It adapts to what hits it (Attunement, D2).** Every hit of a damage type makes that unit 1% harder to hurt with that type, to 30%. Many small hits of one type (kiting Windrunners and Talons, all kinetic) attune Earth fastest; a few big hits barely do. Opponents answer by mixing damage types and by finishing fights quickly.
- **It re-tailors its army (Recasting, D1, D6).** At the Shaping Structure a unit becomes another Earth unit in 15 s for a quarter of the cost. Earth answers a scouted switch (Skai going air, Water going armour) by converting, not by rebuilding.
- **It reshapes the ground (D3, D4).** Raised ground pushes flood water away. Against Water this is Earth's answer to being slowed in floods (enemy deep water halves ground speed, `flood.json`).
- **Matchup intent.** Earth against Water is the long, positional matchup (D7: median at most 1500 s). Earth against Skai is durability against mobility: Skai's kinetic chip damage is what Attunement eats, so Skai must bring blast (Stormcaller, Thunderhead) and air.

### 1.3 Earth and kiting (considered, because of `proposals/skai_early_numbers.md`)

Skai beats Water because Windrunners and Talons kite the Pummeler (melee, Water's plan core). The AI kites when its range exceeds the enemy's by at least 2 and its base speed is at least 0.8 of the enemy's (`roster_numbers_1.md` 1.2). Earth's design choice:

1. **The plan core is ranged and cannot be kited by either faction's early units.** The Sentinel (range 5, speed 2.2) is out-ranged by 1 by the Talon (6) and out-ranges the Windrunner (4), Reef Runner (4) and Spoutling (5): no early unit has the 2-tile gap.
2. **The kitable unit is not the plan core and resists the kite.** The Bruiser (melee) is kited by Windrunner, Talon, Reef Runner, Spoutling, Stormcaller and Brinecaster, like the Pummeler. Attunement makes the kite 1.19 to 1.25 times slower to kill it (section 4.2). It is a stated weakness, not an accident: the AI composition weights it below the Sentinel (package E4).
3. **What kites the Sentinel is artillery.** Stormcaller and Brinecaster (range 7, base speed 2.0; the rule reads base speed, `skai_early_numbers.md` Q-6) meet the rule against it (gap 2; 2.0 is at least 0.8 x 2.2 = 1.76). Earth's answer is the Siege Beast (range 9).
4. Earth itself kites almost nothing (too slow); it wins by standing.

---

## 2. The mechanic: Tailoring (`IFactionMechanic`, ID `tailoring`)

Files: `rts/src/Sim/Factions/Earth/` (`TailoringMechanic.cs`, `AttunementState.cs`, `TailoringEvents.cs`, `RecastUnitCommand.cs`, `RecastUnitCodec.cs`, `RecastUnitScriptParser.cs`, `RaiseGroundCommand.cs`, `RaiseGroundCodec.cs`, `RaiseGroundScriptParser.cs`), registered in `Factions/BuiltInMechanics.cs` (mechanic, both codecs, both script parsers, as `CastWave*` is). `README.md` there is replaced by a real one.

**Eligibility.** A unit is a *Tailoring unit* when its owner's faction has `mechanic_id` equal to the mechanic's `Id` (`sim.Players.TryGet(owner)`, `sim.Content.Factions[faction].MechanicId`). Never compare a faction name.

### 2.1 Step order

| Step (`Simulation.cs` header) | What Tailoring does |
| --- | --- |
| 2 commands | `recast_unit` and `raise_ground` apply here, in (issuer, sequence) order |
| 6 combat | through the new core hook `IIncomingHitHook` (section 5, C2): Attunement scales damage that lands on Tailoring units, and records each landed hit into a buffer (no other state changes) |
| 8 mechanics | `OnTick`, after `flooding` and `momentum` (ordinal: `flooding` < `momentum` < `tailoring`): 8.1 apply buffered hits, 8.2 fade, 8.3 drop entries of dead units, 8.4 lower expired raised tiles |
| 11 hash | `WriteHash` (2.6) |

### 2.2 Attunement

**State** (`TailoringMechanic`): `SortedDictionary<EntityId, AttunementState>`, one entry per Tailoring unit that holds any resistance.

| Field | Type | Unit | Range |
| --- | --- | --- | --- |
| `Resistance` | `SortedDictionary<string, Fix64>` (ordinal keys) | fraction of incoming damage of that type removed | each value in (0, `attunement_cap`]; a type at 0 is removed |
| `LastHitTick` | int | ticks | tick of the latest applied hit, 0 or more |

Hit buffer: `SortedDictionary<EntityId, SortedDictionary<string, int>>` (victim, damage type, hit count), filled in step 6, emptied at the end of step 8. Always empty at hash time.

**Rules** (keys in 2.5):
1. **Which units.** Every Tailoring unit; structures (footprint 1, including walls, gates and buildings under construction) only when `attunement_applies_to_structures` is true. HQs count as units.
2. **Incoming multiplier.** `IncomingDamageMultiplier(sim, target, damageType)` = `One - Resistance[damageType]` for an eligible target with an entry holding that type, else `One`. Read only; resistance changes only in step 8, so every hit landing in one tick sees the same value.
3. **Recording.** `OnHitLanded(sim, target, damageType)` adds 1 to the buffer for (target, type) when the target is eligible. CombatSystem calls it once per `UnitDamagedEvent` it emits, including hits that deal 0 (Last Stand); never for quake damage or anything outside `CombatSystem`.
4. **Gain (8.1).** For each buffered victim in ascending ID that is still live, each type in ordinal order: `r = Fix64.Min(cap, r + gain * count)`; `LastHitTick = tick`. Order does not matter (the update is per type and capped), but the loop order is fixed anyway.
5. **Fade (8.2).** For each entry in ascending ID that got no hit this tick: let `e = tick - LastHitTick`; when `e >= I` and `e % I == 0` (`I` = fade interval in ticks), every type: `r = Fix64.Max(0, r - fade)`; types at 0 are removed. So a unit last hit on tick t loses 0.05 per type on ticks t+200, t+400, ... at 20 ticks per second.
6. **Cleanup (8.3).** Remove entries whose unit is not live or whose `Resistance` is empty (ascending key).
7. **Recast units start fresh** (the new unit has a new ID; Q-6).

Worked example (gain 0.01, cap 0.30): a Bruiser (160 health, armoured) hit by Windrunners (kinetic 6 x 0.75 = 4.5 per hit) dies after 36 hits plain and 45 with Attunement; a Sentinel (100, light) after 17 and 19 Windrunner hits; a Quarrier (50) after 9 either way. Big hits gain little: a Leviathan shell (80 blast) kills a Sentinel before the first point of resistance matters.

### 2.3 Recasting

**Proposal** for everything the doc does not give (D1 gives only 15 s and 25 percent; Q-2 to Q-5).

- **Station.** A building whose definition ID is in `recast_station_units` (tuning, default `["earth.shaping_structure"]`). No unit-schema key: the mechanic's own tuning names it.
- **Command** `RecastUnitCommand(tick, issuer, sequence, EntityId unit, EntityId station, string into)`, script kind `recast_unit` (fields `unit`, `station`, `into`), codec layout: unit (EntityId), station (EntityId), into (string), as the `train_unit` codec writes its definition ID.
- **Rejections, in this order:** `unknown_unit` (unit not live); `not_owner` (issuer valid and not the unit's owner; a script issuer may command any unit); `not_recastable` (the unit is not a Tailoring unit, or is a structure (footprint > 0), an HQ, a worker (`can_gather`) or immobile (speed 0)); `no_station` (station not live, not owned by the unit's owner, or its ID not in `recast_station_units`); `under_construction` (station); `cannot_recast_into` (`into` is not in the owner's faction `units` list, equals the unit's own ID, or names a structure, HQ, worker or immobile unit); `missing_prerequisite` (`EconomyRules.FirstMissingRequirement` for `into`, as `train_unit`); `out_of_range` (edge distance from unit to station above `recast_range_tiles`: compare the squared centre distance with `(range + both radii)^2`); `queue_full` (station queue at `max_queue_length`); `supply_cap` (`SupplyUsed - SupplyOf(unit) + SupplyOf(into) > SupplyCap`); `insufficient_resources`.
- **Price**, for each resource k (common, rare), integers:
  `fee_k = FloorToInt(FromInt(cost_k(into)) * recasting_cost_fraction)`;
  `diff_k = recast_pays_cost_difference ? max(0, cost_k(into) - cost_k(unit)) : 0`;
  `pay_k = fee_k + diff_k`. Nothing is paid back for a cheaper target.
- **Apply:** `owner.Spend(pay)`; emit `UnitRecastEvent`; `sim.RemoveUnit(unit, "recast")` (a `UnitRemovedEvent` only: no `UnitKilledEvent`, no kill credit); `station.EnqueueProduction(into, max(1, SecondsToTicks(recasting_seconds)), payCommon, payRare)` (the core queue change C1). The new unit then appears through the existing production path (spawn tile, rally point, `UnitTrainedEvent`) with full health.
- **Cancel** (`cancel_production` on the entry) refunds what was paid (C1); the original unit is gone. **Station lost:** the entry is lost without refund, as research (`research_and_unlocks.md` R1.1 rule 8).
- Examples at the defaults (section 3 costs): Sentinel to Lancer 25 common + 31 rare (fee 25 / 6, difference 0 / 25); Lancer to Sentinel 25 common; Sentinel to Bruiser 56 common (31 + 25); Bruiser to Sentinel 25 common; Sentinel to Siege Beast 275 common + 100 rare.

### 2.4 Raised ground (proposal for D3 and D4; Q-7)

The doc says Earth raises ground and what water does then (D4), not who raises it, where, or for how long. Default:

- **Who.** Units whose definition ID is in `raise_ground_units` (tuning, default `["earth.guardian"]`). The order is `RaiseGroundCommand(tick, issuer, sequence, EntityId caster, FixVec2 target)`, script kind `raise_ground` (fields `unit`, `x`, `y`), codec as `CastWaveCodec` (caster, point).
- **Rejections, in order:** `unknown_unit`; `not_owner`; `no_ability` (caster not a Tailoring unit or its ID not in `raise_ground_units`); `under_construction`; `out_of_bounds` (`Simulation.IsWithinWorldBounds`); `out_of_range` (centre distance above `raise_range_tiles`, squared compare); `on_cooldown` (`tick < readyTick`).
- **Apply (step 2):** the target tile `c = Terrain.TileOf(target)`; every tile with Chebyshev distance at most `raise_radius_tiles` from `c` and on the map, in ascending tile index, that has `Surface == Dry`, `Blockers == None` and no resource field, becomes `Surface = Raised` (`TerrainGrid.SetSurface`, which raises the terrain event and bumps the version) and gets an expiry `tick + raiseTicks` in `SortedDictionary<int, int> _raised` (tile, expiry tick). Height is unchanged. Already raised tiles are skipped, not refreshed. Then `readyTick[caster] = tick + cooldownTicks` (also when no tile qualified) and `GroundRaisedEvent`.
- **Lowering (8.4):** every `_raised` tile with expiry at most `tick`, ascending index: `SetSurface(Dry)` and remove; one `GroundLoweredEvent` per tick with the count when it is above 0.
- **Water:** the flooding mechanic treats a Raised tile as it treats a building footprint (change W1, section 5): its water is displaced by the existing `FloodRules.Displace` (to the lowest accepting neighbour, ties N, E, S, W: exactly D4) at its next flood update, and no water is accepted while it stays Raised. Waves skip it as they skip footprints.
- **Movement:** ground units on Raised tiles use the existing `terrain.json` key `ground_raised_speed_multiplier` (1.0, placeholder; unchanged).
- Cooldown state: `SortedDictionary<EntityId, int> _raiseReadyTick`, removed when the caster dies (8.3). Query `TryGetRaiseReadyTick(EntityId, out int)` for the AI and Unity, as `FloodingMechanic.TryGetNextWaveTick`.

### 2.5 Tuning keys (`rts/data/tuning/earth.json`, typed by `Data/Tuning/EarthTuning.cs`)

All keys are added in package E1, so later packages move no pin. Comment format as the file already uses.

| Key | Unit | Range | Value | Source |
| --- | --- | --- | --- | --- |
| `recasting_seconds` | seconds | 1 to 60 | 15 | Factions / Earth / Recasting (exists) |
| `recasting_cost_fraction` | fraction of cost | 0 to 1 | 0.25 | Factions / Earth / Recasting (exists) |
| `attunement_gain_per_hit` | fraction per hit | 0 to 0.1 | 0.01 | Factions / Earth / Attunement (exists) |
| `attunement_cap` | fraction | 0 to 1 | 0.30 | exists |
| `attunement_fade_fraction` | fraction per step | 0 to 0.3 | 0.05 | exists |
| `attunement_fade_interval_seconds` | seconds | 1 to 60 | 10 | exists |
| `attunement_applies_to_structures` | boolean | true or false | true | placeholder (Q-5) |
| `recast_station_units` | list of unit IDs | 0 to 8 IDs of buildings (footprint 1) of a faction whose mechanic is `tailoring` | `["earth.shaping_structure"]` | Factions / Earth (Shaping structure named, D6); placeholder |
| `recast_range_tiles` | tiles (edge to edge) | 0.5 to 16 | 3 | placeholder (Q-4) |
| `recast_pays_cost_difference` | boolean | true or false | true | placeholder (Q-2) |
| `raise_ground_units` | list of unit IDs | 0 to 8 IDs of mobile units of a faction whose mechanic is `tailoring` | `["earth.guardian"]` | placeholder (Q-7) |
| `raise_range_tiles` | tiles | 1 to 16 | 6 | placeholder |
| `raise_radius_tiles` | tiles (Chebyshev, whole) | 0 to 4 | 1 (a 3 x 3 patch) | placeholder |
| `raise_duration_seconds` | seconds | 1 to 300 | 30 | placeholder |
| `raise_cooldown_seconds` | seconds | 1 to 300 | 45 | placeholder |
| `raise_display_name` | text | 1 to 40 characters | "Raise Ground" | placeholder (interface_support.md I3 pattern) |
| `raise_description` | text | 1 to 200 characters | "Raises the ground near the target point for a while; flood water runs off it." | placeholder |

Loader validation: the existing pattern (`DataValidationException` naming file and key). Cross-checks in `DataLoader.CheckReferences`: every ID in the two lists exists, belongs to a faction whose `mechanic_id` is `tailoring`, stations have footprint 1 and no `trains`, raisers have speed above 0. Tick conversions (`max(1, SecondsToTicks(x))`) are derived, not hashed (the tuning digest covers them).

### 2.6 State hash

`TailoringMechanic.WriteHash`, in order: the Attunement entry count, then per entry ascending ID: ID, `LastHitTick`, type count, per type ordinal: name, resistance; the hit-buffer entry count (always 0 at hash time; writing it catches a leak); `_raised` count, then per tile ascending: tile, expiry tick; `_raiseReadyTick` count, then per caster ascending: ID, ready tick. Recasting has no mechanic state: the station's queue (core-hashed, C1) holds it. Update `HashCoverageTests` and the hash-order paragraph of `specs/README.md`.

### 2.7 Events, queries, interactions

**Events** (`TailoringEvents.cs`): `UnitRecastEvent(tick, EntityId unit, EntityId station, PlayerId owner, string fromId, string intoId, int paidCommon, int paidRare)`, kind `"unit_recast"`, emitted before the `UnitRemovedEvent`; `GroundRaisedEvent(tick, EntityId caster, PlayerId owner, FixVec2 target, int tilesRaised)`, kind `"ground_raised"`; `GroundLoweredEvent(tick, int tilesLowered)`, kind `"ground_lowered"`. No per-hit Attunement event (it would fire on every hit); Unity reads `TryGetAttunement(EntityId, out IReadOnlyDictionary<string, Fix64>)`.

**Interactions:**
- **Flooding:** raised tiles displace and refuse water (2.4, W1). Earth units are ground units: enemy shallow water 0.85, deep 0.5 (`flood.json`); own-team water does not slow them. Drench hits (Spoutling, Coral Turret, Grand Shell) attune `drench`; the drench counter only acts on flyers.
- **Momentum:** independent. Momentum scales the attacker's outgoing damage at fire time; Attunement scales the victim's incoming damage at landing (C2). Both multiply.
- **Statuses:** none read or written. Earth has no flyers, so Grounded and Slowed never apply to Earth units; the Gravity Spire grounds enemies through the existing `grounding_ability` (section 3).
- **Cycles:** Windstorm cuts ground ranged range by 1 (Sentinel 5 to 4, Lancer 7 to 6); Quake damages static defences and walls outside `CombatSystem`, so it never attunes; Core surge raises outgoing damage through the core and stacks with Attunement. A quake path never toggles on a tile a raise skipped (raises need `Blockers == None`), and a quake-path wall placed on a raised tile leaves the surface alone.
- **Walls:** Earth walls and gates are ordinary core walls (`is_wall`, `is_gate`). Raises skip any tile with a blocker. A structure may be placed on a raised tile; lowering only resets the surface.
- **Fog:** nothing new is hidden or revealed by the simulation. Enemy Attunement and station queues are presentation the UI shows only for what the local team sees; terrain changes are global like floods.
- **Determinism notes:** no random draws; every collection sorted (`SortedDictionary`, ordinal strings); the hit buffer is filled in the combat order and applied in key order; commands in (issuer, sequence) order; tiles in ascending index; all values `Fix64` or int.
- **Reusable by Fire:** C2 (`IIncomingHitHook`) and C1 (queue entries with their own length and price) are faction-neutral; Scorching can use `SurfaceState.Scorched` with the same displace-and-expire pattern as 2.4.

---

## 3. Roster

IDs and display names are placeholders (the developer renames at the end, `CONCEPT_BRIEF.md`). Every number is a **placeholder** unless marked D-number. Fields are the ones existing unit files use (`water/grasper.json` pattern; comment lines as there; `$doc` names the job, the fight it wins and the one it loses).

### 3.1 Mobile units (`rts/data/units/earth/`)

| ID (display) | Art | kind, layer | health | speed t/s | supply | radius t | cost c/r | build s | armour | sight t | weapon: damage, type, range t, cooldown s, hit delay ticks, targets; extras | other keys |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `earth.quarrier` (Quarrier) | round 22 worker | unit, ground | 50 | 2.0 | 1 | 0.35 | 50/0 | 12 | light | 8 | 3, kinetic, 0.3, 1.0, 0, G W | `can_gather` true |
| `earth.sentinel` (Sentinel) | round 10 | unit, ground | 100 | 2.2 | 2 | 0.45 | 100/0 | 20 | light | 9 | 8, kinetic, 5, 1.0, 2, G W A | |
| `earth.bruiser` (Bruiser) | round 10 | unit, ground | 160 | 2.0 | 2 | 0.55 | 125/0 | 22 | armoured | 8 | 11, blast, 1, 1.2, 0, G W | |
| `earth.lancer` (Lancer) | round 22 | unit, ground | 85 | 2.2 | 2 | 0.4 | 100/25 | 22 | light | 10 | 18, kinetic, 7, 1.5, 2, A only | |
| `earth.guardian` (Guardian) | round 22 | unit, ground | 160 | 2.0 | 3 | 0.6 | 150/40 | 30 | armoured | 9 | 6, kinetic, 3, 1.0, 2, G W | `shield_dome` radius 3, pool 150, regen delay 4 s, regen 25/s (the Shellback's values); `requires` `["earth.guardian_plans"]`; raises ground (2.4) |
| `earth.siege_beast` (Siege Beast) | round 22 | unit, ground | 420 | 1.4 | 4 | 1.2 | 300/80 | 60 | armoured | 12 | 66, blast, 9, 3.0, 2, G W; `splash_radius_tiles` 1.25, `structure_damage_multiplier` 1.5 | `requires` `["earth.resonance_vault", "earth.siege_beast_plans"]` |
| `earth.titan` (Titan, HQ) | round 20 | unit, ground | 2000 | 0.8 | 0 | 1.4 | 0/0 | 60 | armoured | 12 | 10, kinetic, 5, 1.0, 2, G W A | `hq`: `is_hq` true, `rooted_armour_type` structure, `uprooted_armour_type` armoured, `worker_unit` `earth.quarrier` (D10: slowest and toughest: Great Aerie 1500 / 1.5, Grand Shell 1800 / 1.0) |

### 3.2 Buildings (`kind` building, layer ground, `footprint` 1, speed 0, armour structure)

| ID (display) | Job (art, round 20) | health | cost c/r | build s | sight | supply | keys |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `earth.quarry_hub` (Quarry Hub) | drop-off | 400 | 100/0 | 20 | 8 | 0 | `is_drop_off` |
| `earth.column_cluster` (Column Cluster) | supply | 350 | 100/0 | 20 | 8 | 0 | `provides_supply` 8 (Q-9) |
| `earth.forge_ring` (Forge Ring) | production | 450 | 150/0 | 25 | 8 | 0 | `provides_supply` 8, `trains` `[sentinel, bruiser, lancer, guardian, siege_beast]` (earth.-prefixed) |
| `earth.shaping_structure` (Shaping Structure) | recasting (D6) | 400 | 150/0 | 30 | 8 | 0 | listed in `recast_station_units` |
| `earth.resonance_vault` (Resonance Vault) | tech | 400 | 150/50 | 30 | 8 | 0 | `researches` `["earth.guardian_plans", "earth.siege_beast_plans"]` |
| `earth.gravity_spire` (Gravity Spire) | static defence that grounds flyers (D5, D6) | 320 | 100/0 | 20 | 9 | 1 | `is_static_defence`; weapon 6, kinetic, 7, 1.0, 2, G W A; `grounding_ability` (display "Gravity Pull", range 7, radius 2, cooldown 30, the Downdraft's values; cast with the existing `cast_grounding`, Q-8) |
| `earth.stone_wall` (Stone Wall) | wall | 200 | 25/0 | 5 | 3 | 0 | `is_wall` |
| `earth.stone_gate` (Stone Gate) | gate (not drawn yet) | 200 | 50/0 | 10 | 3 | 0 | `is_wall`, `is_gate` |

Faction file `rts/data/factions/earth.json`: `id` earth, `display_name` "Earth" (placeholder), `mechanic_id` "tailoring", `hq_unit` `earth.titan`, `units` in the menu order of the two tables. Update the `mechanic_id` comment range in all three faction files to list `"tailoring"`.

### 3.3 Research (`rts/data/research/earth/`), same tree size as Skai and Water (`research_and_unlocks.md` decision 4)

| ID | Display | At | Gates | cost c/r | seconds |
| --- | --- | --- | --- | --- | --- |
| `earth.guardian_plans` | Guardian Plans | Resonance Vault | Guardian | 25/125 | 30 |
| `earth.siege_beast_plans` | Siege Beast Plans | Resonance Vault | Siege Beast (also needs the Vault standing) | 25/175 | 45 |

Total 50 common, 300 rare, 75 s: equal to both trees. Mirror by tier: the top item gates the capstone (as Leviathan, Thunderhead); the mid item gates the mid unit at 150/40 and 30 s (the Stormcaller and Brinecaster band). Earth has no mid artillery, so the mid item gates the Guardian (Q-10).

### 3.4 Roles and counters (rule 7 of P-005 as replaced: these go into `rts/data/scripts/fights/matchups.json` once measured)

Paper margins from section 4.1 (Earth's view, flat, equal value, no kiting).

| Unit | Role | Counters (paper) | Countered by | Kiting |
| --- | --- | --- | --- | --- |
| Quarrier | gather, build | - | Windrunner, Reef Runner raids | - |
| Sentinel | core ranged, hits air | Windrunner +0.32, Talon +0.41 (before Momentum), Roc Rider +0.47, Spoutling +0.59, Brinecaster and Stormcaller (if they do not kite) | Pummeler -0.74, Shellback -0.29 | not kitable by any early unit; kited by Stormcaller |
| Bruiser | armour-breaking melee holder (blast fists, ignores domes as melee) | Pummeler +0.23, Shellback +0.70, Leviathan +0.76 | air (cannot hit it); every ranged unit fast enough to kite it | kitable by design, 1.19 to 1.25x tougher against kinetic kiters |
| Lancer | anti-air specialist | Roc Rider +0.22 (+ 2 tiles range), Thunderhead +0.48 (before splash) | every ground and water unit (cannot hit them) | out-ranges the Roc by 2 but too slow to kite it |
| Guardian | support: shield dome, raises ground | Stormcaller +0.25 | everything in a straight fight (it is not a fighter) | - |
| Siege Beast | capstone: siege and long-range blast | Shellback +0.60, Brinecaster +0.60, Stormcaller +0.73, Leviathan +0.28 | Pummeler -0.40, Reef Runner -0.13, every flyer | out-ranges all but the Leviathan (equal 9) |
| Gravity Spire | static defence, grounds flyers on order | flyers (Roc, Thunderhead) once grounded | Brinecaster, Siege-range artillery, Quake | - |

Design rules (P-005 1.6) on paper: rule 1 (air is hit by Sentinel and Lancer, plus the Spire); rule 4 (every Earth unit wins and loses at least one pair; Bruiser is closest to failing "no dominant unit", it loses only to air and kiting); rule 8 (Siege Beast needs the Vault).

---

## 4. Paper balance

### 4.1 Method (stated so it can be checked)

Lanchester square law at equal army value V: a side of n = V / cost units of health h and damage per second d against the enemy's armour has strength n^2 x d x h. Earth's margin = sqrt(1 - S_enemy / S_earth) when Earth is stronger, else -sqrt(1 - S_earth / S_enemy). d = damage x `combat.json` multiplier / cooldown. Attunement multiplies Earth's h by f = (hits to kill with Attunement) / (hits to kill without), computed per pair from the enemy's hit size after armour. **Not modelled:** range head-starts, splash, domes, kiting, Momentum (up to x1.2 on Skai's d while moving), flood speed, melee approach. **Calibration:** the same method gives Pummeler against Windrunner +0.74 and against Talon +0.77; `--fights` measured +0.60 to +0.66 and +0.56 to +0.59. Paper over-rates melee by about 0.15. The script lives only in the designer's scratchpad; the table is reproducible from the formula.

Worked example, Sentinel against Windrunner: Sentinel d = 8 x 1.0 / 1.0 = 8, h = 100, cost 100; Windrunner hit on a light Sentinel = 6, plain 17 hits, with Attunement 19 hits, f = 19/17 = 1.12; S_earth / V^2 = 8 x 100 x 1.12 / 100^2 = 0.0896. Windrunner d = 6 x 1.0 / 0.8 = 7.5, h = 60, cost 75: 7.5 x 60 / 75^2 = 0.080. Ratio 1.12, margin sqrt(1 - 1/1.12) = +0.32. With full Momentum (x1.2 to Skai) the ratio is 0.93: about even.

### 4.2 Results (Earth's view; `layer` = one side cannot hit the other)

| Earth \ enemy | Windrunner | Talon | Stormcaller | Roc | Thunderhead | Reef Runner | Pummeler | Shellback | Spoutling | Brinecaster | Leviathan |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Sentinel | +0.32 | +0.41 | +0.88 | +0.47 | +0.64 | +0.13 | **-0.74** | -0.29 | +0.59 | +0.83 | +0.51 |
| Bruiser | +0.56 | +0.59 | +0.80 | layer -1 | layer -1 | +0.50 | +0.23 | +0.70 | +0.52 | +0.73 | +0.76 |
| Lancer | layer -1 | layer -1 | layer -1 | +0.22 | +0.48 | layer -1 | layer -1 | layer -1 | layer -1 | layer -1 | layer -1 |
| Guardian | -0.67 | -0.65 | +0.25 | layer -1 | layer -1 | -0.70 | -0.88 | -0.76 | -0.69 | -0.45 | -0.70 |
| Siege Beast | +0.27 | +0.40 | +0.73 | layer -1 | layer -1 | -0.13 | -0.40 | +0.60 | +0.26 | +0.60 | +0.28 |

Without Attunement the Bruiser's row reads +0.38, +0.48, +0.80, -, -, +0.25, **-0.23**, +0.65, +0.43, +0.73, +0.61: Attunement is what makes it beat the Pummeler.

Attunement as an effective-health factor, by attacker (hits to kill with / without):

| Earth target | Windrunner | Talon | Roc | Pummeler | Spoutling | Brinecaster | Thunderhead, Leviathan |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Sentinel (100, light) | 1.12 | 1.08 | 1.00 | 1.00 | 1.10 | 1.00 | 1.00 |
| Bruiser (160, armoured) | 1.25 | 1.19 | 1.06 | 1.11 | 1.12 | 1.00 | 1.00 |
| Siege Beast (420, armoured) | 1.35 | 1.34 | 1.27 | 1.30 | 1.29 | 1.08 | 1.00 |
| Titan Rooted (2000, structure) | 1.42 | 1.42 | 1.41 | 1.41 | 1.42 | 1.27 | 1.24, 1.15 |

Reading: Attunement is worth 8 to 42 percent of health against small repeated hits and nothing against heavy shells. That is the intended anti-chip, anti-kite effect, and it is why Skai and Water must mix damage types.

### 4.3 Soft-counter cap

The cap is +0.35 on cross-faction pairs (`roster_numbers_1.md` 3.2; a guard for changes, but I apply it to new units). Pairs over it on paper, honestly listed: Sentinel against Talon, Roc, Thunderhead, Spoutling, Stormcaller, Brinecaster, Leviathan; Bruiser against nearly every ground unit; Siege Beast against Shellback, Brinecaster, Stormcaller; and the Pummeler over the Sentinel (-0.74). Most of the Sentinel's and Bruiser's are against units that out-range or kite them in play (paper ignores both), and the existing roster has the same pattern (Pummeler +0.6 over Windrunner, measured). The binding check is therefore the measured **composition** ceiling in bar EB-5 (E-M), not unit pairs; unit pairs above +0.35 are reported, and one revision round may lower the Bruiser (health first) if EB-5 fails.

### 4.4 Timeline against the two factions (inference from data; the AI runs of E-M replace it)

| Window | Earth | Against Skai | Against Water |
| --- | --- | --- | --- |
| 0 to 120 s | Forge Ring first (150, 25 s, gives supply 8), first Sentinel about 70 to 80 s (Skai's first Windrunner 69 s, Water's first Reef Runner 90 s). No fast unit. | **Earth's weakest window**: Windrunner raids on Quarriers (9 hits, 6.4 s per Windrunner; Attunement does not help a 50-health worker). Answer: one Gravity Spire per field and the Titan's gun (range 5). | Reef Runner raids as above; floods not yet large. |
| 120 to 300 s | Sentinel and Bruiser line, Gravity Spires; Shaping Structure optional. | Straight fights about even to Earth-favoured (4.1 with Momentum); Skai's kite has no target in the Sentinel and a 1.25x tougher one in the Bruiser. Roc Riders (first at 274 s median) meet Sentinels and Spires. | Pummelers beat Sentinels; Bruisers beat Pummelers. Floods start to slow Earth (deep 0.5); raised ground needs the Guardian, so it comes after research. |
| 300 to 600 s | Research, Guardian and Lancers or Siege Beasts; Recasting to answer the scouted mix. | Skai switches to air and blast; Earth recasts Sentinels or Bruisers into Lancers (25 c + 31 r, 15 s each). | Water's mixed damage types slow Attunement; Earth raises ground at chokes; Siege Beasts out-range Brinecasters. |
| 600 s and later | Siege Beasts, Titan relocation. | Thunderheads against Lancers (+0.48 before splash). | Leviathan against Siege Beast about even (+0.28); D7 caps the median length at 1500 s. |

Main risks: the early raid window (Earth trades reach for durability, as Water does, see `roster_numbers_1.md` 1.5 point 3); the Bruiser's straight-fight strength; Pummeler over Sentinel if the AI over-weights the Sentinel against Water.

---

## 5. Core changes (two, both faction-neutral)

| ID | Change | Why it does not name a faction | Where |
| --- | --- | --- | --- |
| **C1** | **Production queue entries carry their own length and price.** `Unit.EnqueueProduction(string id, int ticks, int paidCommon, int paidRare)`; a private parallel list keeps (ticks, paid common, paid rare) per entry; `ProductionQueue` (IDs) stays as it is for callers. `FinishProductionHead()` starts the next entry with **its stored** length (no `nextTicks` argument; `EconomyRules.QueueEntryTicks` is used only at enqueue time by `train_unit`). `cancel_production` refunds the stored price. `Unit.WriteHash` writes, after each queued ID, its ticks and paid amounts. | A refund of what was actually paid and a length fixed when queued are general rules; today they equal the definition values, so `train_unit` and research behave exactly as before. | `Units/Unit.cs`, `Economy/EconomySystem.cs`, `Commands/EconomyCommands.cs` |
| **C2** | **`IIncomingHitHook`**, the victim-side twin of `IDamageModifier`: `string Id`; `Fix64 IncomingDamageMultiplier(Simulation sim, Unit target, string damageType)` (read only, clamped at 0 or more); `void OnHitLanded(Simulation sim, Unit target, string damageType)` (may only write the hook owner's own buffer). `Simulation.RegisterIncomingHitHook` (only from `OnMatchStart`, sorted by `Id`, duplicate throws, as `RegisterDamageModifier`); `IncomingHitHooks`; `ComputeHash` writes the count and Ids after the speed modifiers. `CombatSystem`, at all three places health is reduced by a weapon (immediate hit, due pending hit in 6b, each blast victim): multiply the damage left after dome absorption by every hook in ascending `Id`, then the invulnerability check, `SetHealth`, `UnitDamagedEvent`, then `OnHitLanded` for every hook in ascending `Id`. The damage type is the firing weapon's: add `DamageType` (string) to `PendingHit` and to `PendingHitQueue.WriteHash`, filled at fire time. Update the header of `CombatSystem.cs` and step 6 of `Simulation.cs`. | It knows only targets and damage-type strings; Fire's resistances or any future armour mechanic can use it. | `Combat/IIncomingHitHook.cs` (new), `Combat/CombatSystem.cs`, `Combat/PendingHit.cs`, `Combat/PendingHitQueue.cs`, `Simulation.cs` |

Not core but outside `Factions/Earth`:
- **W1** (package E5, in the Water mechanic): where `FloodingMechanic` fills `field.Footprint[i]` from the tile blockers, also set it when `tile.Surface == SurfaceState.Raised`. Reads a core enum; names no faction.
- **Loader:** `EarthTuning` gains the keys of 2.5 (the existing faction-tuning-in-core pattern, already listed as debt in `CHANGELOG.md`); no unit-schema change (stations and raisers are tuning lists).
- **Harness:** `GameTrace` counts every `UnitRemovedEvent` as a loss; it must skip reason `"recast"` (E3). `SummaryObserver` and the ledger must be checked the same way.

---

## 6. Build packages, in order

Every Sim package: Sonnet builder, then the `sim-reviewer` (Opus) determinism review before merge. Test setup unless stated: `TestWorld.StartedEconomy()` (20 ticks per second), shipped tuning, test-local catalogs for test units. "Fold" means the expected `Fix64` is computed in the test by the same operations in the same order.

### E1: core hooks C1 and C2, all Earth data, mechanic shell (one re-pin)

Scope: C1, C2; the 15 unit files, 2 research files, faction file and all `earth.json` keys of section 3 and 2.5 with comments; `TailoringMechanic` registered with `Id` "tailoring", empty `OnTick`, `WriteHash` writing the four counts (all 0); loader cross-checks of 2.5; a script `rts/data/scripts/earth_smoke.json` (as `smoke.json`, player 1 faction `earth`, train orders for Sentinels and Bruisers). Adding data moves the content digest, so **every pin moves once here**; later packages move no Skai or Water pin.

Tests (`Sim.Tests/Earth/EarthDataTests.cs`, `Combat/IncomingHitHookTests.cs`, `Economy/QueueEntryTests.cs`):
- E1-1 `rts/data` loads; faction `earth` has `mechanic_id` "tailoring", `hq_unit` `earth.titan`, 15 units; Earth research totals 50 common, 300 rare, 75 s and equal Skai's and Water's totals.
- E1-2 Each loader cross-check of 2.5 rejects a bad value naming file and key (station with `trains`; raiser with speed 0; unknown ID; ID of a non-Tailoring faction).
- E1-3 C1: train a 20 s unit then cancel: refund equals the definition cost (unchanged behaviour). Test-local entries A (100 ticks, paid 25 / 6) and B (50 ticks): B spawns 150 ticks after A started; cancelling A refunds 25 / 6.
- E1-4 C2: a test hook returning 0.5 for "kinetic": a kinetic 10 hit on a light target removes 5; a blast hit is unchanged; a delayed hit uses the multiplier at landing; each blast victim is multiplied; `OnHitLanded` is called once per `UnitDamagedEvent`, in event order, with the weapon's damage type, including a 0-damage hit on an invulnerable HQ.
- E1-5 C2 registration outside `OnMatchStart` throws; duplicate Id throws; two hooks multiply in ordinal Id order.
- E1-6 Hash coverage: hook Ids, queue entry ticks and paid amounts, `PendingHit.DamageType` each change the hash when changed.
- E1-7 Gravity Spire (data reuse): a complete Spire given `cast_grounding` at a Roc Rider 5 tiles away grounds it for 80 ticks; on cooldown for 600 ticks.
- E1-8 Skai and Water play is unchanged except hashes: the `aggressive_s5` trace ends on the same tick as before; `--fights` records for Skai and Water sides identical ignoring `seed` and `state_hash`; `earth_smoke.json` runs twice to the same hash, pinned.
- Re-pins: the table in `roster_numbers_2.md` (smoke, economy_smoke, traces, `V2ReferenceHash`, `S3SelfTraceHash`, ablation hashes, `tutorial_01`); each explained by the content digest or C1/C2 hash layout; `HANDOFF_UNITY.md` and `STATUS.md` pins updated.

### E2: Attunement

Scope: 2.2, 2.6 (Attunement part), registration of the hook in `OnMatchStart`, `TryGetAttunement`. Tests (`Sim.Tests/Earth/AttunementTests.cs`), setup: Earth victim (light, 100 health, Tailoring owner) and an enemy test shooter (kinetic 10, cooldown 1 s, range 5, no hit delay) unless stated.
- A-1 Ticks: fade interval 200 at 20 tps, 300 at 30 tps.
- A-2 First hit removes 10; after that step kinetic resistance is 0.01; the next hit removes `10 * (1 - 0.01)` (fold).
- A-3 Thirty-one hits one second apart: resistance after hit 30 and 31 is `Min(cap, fold)`; the 32nd hit removes `10 * (1 - 0.30)` = 7 (victim at 1000 health for this test).
- A-4 Three shooters hit on the same tick: all three remove 10; resistance after the step is 0.03.
- A-5 Blast hits add only `blast`; kinetic damage is unaffected by blast resistance.
- A-6 Fade: last hit on tick t at 0.30: 0.30 at the end of tick t+199, 0.25 at t+200, 0.20 at t+400, entry gone at t+1200; a hit at t+300 restarts the count (next fade at t+500).
- A-7 A blast's splash victims each gain one hit.
- A-8 Non-Tailoring victim: no entry, multiplier One. Structure victim: entry with the switch true, none with false.
- A-9 Quake damage (planetary_cycles test setup) gives no entry.
- A-10 Hash: two identical runs equal at every hash tick; one extra hit changes the next hash; the buffer count written is 0.

### E3: Recasting

Scope: 2.3, `RecastUnit*` files, codec, script kind, `UnitRecastEvent`, harness loss filter. Tests (`Sim.Tests/Earth/RecastTests.cs`), setup: Earth player with 1000 common and 500 rare, a complete Shaping Structure at (10.5, 10.5), a Sentinel at (12.5, 10.5).
- R-1 Sentinel into Lancer: pays 25 common, 31 rare; `unit_recast` then `UnitRemovedEvent` reason "recast", no `UnitKilledEvent`; queue holds `earth.lancer`, 300 ticks, paid 25 / 31; a Lancer appears 300 ticks later with full health and a `UnitTrainedEvent`.
- R-2 Each rejection of 2.3, one test each, in order (two failing conditions give the earlier reason).
- R-3 Prices: Lancer to Sentinel 25 / 0; Sentinel to Bruiser 56 / 0; Bruiser to Sentinel 25 / 0; with `recast_pays_cost_difference` false, Sentinel to Bruiser 31 / 0.
- R-4 Cancel refunds 25 / 31; the Sentinel does not come back. Station destroyed mid-recast: no refund, no unit.
- R-5 Supply: at cap, Sentinel (2) into Guardian (3) is `supply_cap`; into Lancer (2) is accepted.
- R-6 Siege Beast without plans: `missing_prerequisite`; a sixth recast: `queue_full`.
- R-7 Codec round trip; script parse with unknown keys rejected; a replay of a recast match gives `REPLAY OK`.
- R-8 Harness: a scripted game with one recast counts no loss in `GameTrace` or the ledger.
- R-9 Determinism: two runs equal; recasting one tick later changes the next hash.

### E4: AI plan and harness cells (no Sim change)

Scope: an `earth` faction plan in `rts/data/ai/aggressive_s5.json` only (worker `earth.quarrier`, scout `earth.sentinel`, supply `earth.column_cluster`, drop-off `earth.quarry_hub`; build order Forge Ring at 0, Column Cluster at 6, second Forge Ring at 12, Column Cluster at 16; composition Sentinel 30, Bruiser 15, Lancer 10, Siege Beast 10, Guardian 5; one opening `earth_standard` weight 1 with that order; all weights placeholders); matchups `earth_vs_skai`, `earth_vs_water`, `earth_vs_earth` added to `tuning/harness_batch.json` (outside the digest). The AI never recasts or raises ground (later spec); it casts the Spire's grounding only where `use_casts` is on (rule CG already walks every own unit with a `grounding_ability`, structures included).
- AI-1 `aggressive_s5` Skai-versus-Water trace hash and end tick unchanged.
- AI-2 An `earth_vs_skai` and an `earth_vs_water` game on `prototype_1v1` end decided within the harness time limit with no rejected-command storm (fewer than 1 rejected command per 10 issued).
- AI-3 The batch report shows the `earth_vs_water` median-length limit as PASS or FAIL, no longer DEFERRED.

### E5: raised ground

Scope: 2.4, W1, the `RaiseGround*` files, codec, script kind, events, `TryGetRaiseReadyTick`. Build on the defaults unless the developer has answered Q-7 differently. Tests (`Sim.Tests/Earth/RaiseGroundTests.cs`), flat 32 x 32 map, Guardian at (5.5, 5.5):
- G-1 Raise at (8.5, 5.5): the 9 tiles around (8, 5) become Raised, a `ground_raised` event with 9; they read Dry again on tick +600 (30 s) with one `ground_lowered` of 9; cooldown blocks until tick +900.
- G-2 Skips: a tile with a wall, a footprint, a gate, a resource field or already Raised stays as it was; the count excludes it.
- G-3 Water (flooding test setup, a team's shallow water on the patch): at the next flood update the raised tiles hold 0 and their water sits on the lowest neighbours (N, E, S, W ties), with `FloodWaterRemovedEvent` reason "displaced_off" for any that fit nowhere; no water enters while Raised; a wave over the patch adds none to it.
- G-4 Rejections in order (`no_ability` for a Sentinel; `out_of_range` at 6.1 tiles).
- G-5 Codec, script and replay round trip; determinism and hash as R-9.

### E-M: measurement (harness runs, no code; report `rts/docs/reports/earth_first/`)

Fight settings file `rts/data/scripts/fights/earth_faction.json` (outside the digest): the five Earth combat units plus composition `earth_ai_mix` (3 Sentinel, 2 Bruiser, 1 Lancer, 1 Siege Beast) against every Skai and Water combat unit and both `*_ai_mix`, flat 750 and 1500 and 1200 (held out), both seats. Bars, fixed before any run:

| ID | Pair | Pass when |
| --- | --- | --- |
| EB-1 | Lancer against Roc Rider | Earth wins at least 4 of 6; mean margin +0.10 to +0.45 |
| EB-2 | Bruiser against Pummeler (paper +0.23, all of it from Attunement) | Earth wins at least 4 of 6; mean margin +0.05 to +0.45 |
| EB-3 | Pummeler against Sentinel (the stated counter) | Water wins at least 4 of 6 |
| EB-4 | Rule 4 | every Earth combat unit wins at least one and loses at least one cross-faction pair at 1500 |
| EB-5 | Composition ceiling | `earth_ai_mix` against `skai_ai_mix` and against `water_ai_mix`: mean margin from -0.35 to +0.35 |
| EB-6 | HQ floor (`hq_floor.jsonl`) | a Rooted Titan lasts at least 15 s against every 30-supply army; no Earth 30-supply army kills a Rooted Great Aerie or Grand Shell in under 15 s |

One revision round allowed (numbers only, a new held-out value), then the developer decides. Then the AI cells as **information, not a gate** (P-005 decision 11: AI-versus-AI results measure the AI first): `--balance --profile aggressive_s5 --maps prototype_1v1 --matchups earth_vs_skai,earth_vs_water --games 72` and `earth_vs_earth --games 24`, base seed 20261223 (the builder confirms it appears in no file on any `origin` branch before running, as `skai_early_numbers.md` 4.2 did). Reading rule for the developer's question ("is Skai-beats-Water a Water problem or general?"), stated before the run: Skai wins at least 60 of 72 against Earth reads as general (mobility and the AI's kite favour Skai against any slower faction); Skai wins at most 40 of 72 reads as Water-specific; in between is inconclusive. Caveat: the Earth plan is untuned, so a lopsided result may be the plan.

### E-U: hand-off to the PC session (Unity, after E1 to E5; specs `player_interface*.md` patterns)

1. Earth in the skirmish setup faction list; cubes until models exist.
2. Command card: a Recast button group on selected recastable units when a station is in range (`into` options with price from 2.3; disabled with the rejection reason otherwise); queue icons at the station show recasts; `unit_recast` plays a dissolve into the station instead of a death.
3. Attunement: per selected unit, one small bar per damage type from `TryGetAttunement`, only for units the local team sees.
4. Raise Ground: point targeting like the wave (`raise_display_name`, `raise_description`, cooldown from `TryGetRaiseReadyTick`); draw Surface Raised tiles on `TerrainChangedEvent`.
5. Gravity Spire: the existing `cast_grounding` input with a structure selected.
6. `RejectionTexts.cs`: `not_recastable`, `no_station`, `cannot_recast_into` (suggested: "This unit cannot be recast", "Needs a Shaping Structure", "Cannot recast into that").
7. Repeat the Unity-versus-headless hash check after E1 (every pin moves).

### E-A: art (billed; nothing is generated without the developer's say)

Approved concepts exist for the sentinel, bruiser, Titan (both states) and seven buildings; round 22 (worker, lancer, guardian, siege beast) waits on the developer's marks; the gate is not drawn. Needed after approval, following the trial-2 pipeline (`CONCEPT_BRIEF.md`): front/side/back model sheets and Tripo3D models for 6 units, the Titan in 2 states, 8 buildings (with the gate), rigging for the 6 units. Ask first: approve round 22, and the credit budget (470 Tripo credits were left on 18 Nov).

---

## 7. Questions for the developer (defaults in force until you reply)

| # | Question | Default |
| --- | --- | --- |
| Q-1 | The design doc's Earth section is not in the repository; this spec is built from 11 quoted fragments (1.1). Can you paste the section into `rts/docs` (or confirm the proposals below)? | Build on this spec; revise when the text arrives. |
| Q-2 | Recast price: "25% of cost" of which unit, and may a cheap unit be recast into an expensive one for 25 percent? | 25 percent of the **target's** cost plus any upward cost difference; nothing back downward (`recast_pays_cost_difference` true). |
| Q-3 | Does a recast unit keep its damage (health fraction)? | No: it appears at full health (a recast doubles as a repair, priced by 15 s and the fee). |
| Q-4 | How is a unit recast: walk in, or stand near? How many at once? | Within 3 tiles of a Shaping Structure; up to `max_queue_length` (5) queued per station, one at a time. |
| Q-5 | Do structures and the HQ attune? | Yes (`attunement_applies_to_structures` true). |
| Q-6 | What resets the fade ("out of combat")? Does a recast keep Attunement? | Only being hit resets it (firing does not); a recast unit starts at 0. |
| Q-7 | Raised ground: who raises it, how big, how long, does it change height? | The Guardian, a 3 x 3 patch within 6 tiles, 30 s, cooldown 45 s, height unchanged, floods run off and stay off (2.4). Built last (E5). |
| Q-8 | Does the Gravity Spire ground flyers by itself, or on the player's order? | On order, with the existing `cast_grounding` (no core change). Automatic would need a small core rule. |
| Q-9 | Supply: a supply-only Column Cluster (as drawn) plus supply on the Forge Ring, or supply on producers only as Skai and Water do? | Both give 8 (as in 3.2). |
| Q-10 | Which unit does the mid research item gate? | The Guardian. |
| Q-11 | Is the Lancer air-only (useless against Water unless recast)? | Yes: Recasting is the answer; the Sentinel also hits air. |
| Q-12 | Earth has no fast raider or scout. Keep it that way? | Yes: Earth answers raids with Gravity Spires, the Titan and walls; the early raid window is the stated risk (4.4). |
| Q-13 | Approve concept round 22 and the 3D model budget (E-A)? | No generation until you say. |

Measured items I could not do here: every margin in section 4 is paper arithmetic (no Earth data exists to run `--fights`); calibration says paper over-rates melee by about 0.15.
