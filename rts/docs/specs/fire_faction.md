<!-- rts/docs/specs/fire_faction.md -->
<!-- Build spec for the Fire faction (Phase 6): what the repository holds of the design doc's Fire text (very little), the lessons from the Earth build, Scorching as an IFactionMechanic plug-in with ID "scorching", measured role frames in place of a roster the design doc keeps outside the repository, one faction-neutral core hook, build packages F0 to F4 with acceptance tests, a measurement package with bars fixed before any run (including AI-game bars that fight margins cannot pass), the PC-session hand-off, and the open questions with defaults and the packages each one blocks. Every number not given by the design doc is a placeholder. Part of rts/docs/specs (index: README.md); built by Sonnet builders, each Sim package reviewed by the sim-reviewer. -->
# Spec: the Fire faction (mechanic ID `scorching`)

**Revision 1, 3 Dec 2026**, against `main` at `7c0200a` (measurements on `31491f6`; the commits between change documentation only). Template: `specs/earth_faction.md` revision 2.1 and what its build reports (`reports/earth_e1` to `earth_e5`, `earth_first`) found.

**Ground rules.** Data-driven: every number is in `rts/data` (unit files, `tuning/fire.json`), each with the CLAUDE.md comment line, and every number the design doc does not give is a **placeholder**. The core never names Fire: the mechanic compares its own ID with the owner's faction `mechanic_id`, as Momentum and Tailoring do, and is registered only in `Factions/BuiltInMechanics.cs`. Determinism: `Fix64` and integers only, sorted-ID iteration, no random draws, a stated order and tie-break for every loop.

**What this spec can and cannot settle.** The design doc's Fire text is not in the repository (1.1). It names two mechanics and gives one rule for one of them. So: Scorching is specified in full on a stated proposal (section 2, every choice a question with a default); Burnout is **not** specified (no rule exists to build, Q-3); the roster is **not** specified as units, because new units beyond the design doc need a separate proposal (standing decision). Section 3 gives measured **role frames** instead, ready to be attached to whatever units the design doc or that proposal names. Packages that need the roster are marked blocked (section 7).

---

## 1. Identity, sources and lessons

### 1.1 What the repository holds of the design doc

The Game Design Proposal (26 Oct, updated 16 Nov) is outside the repository. Searched: every file on `main`, every `origin` branch for "Burnout", the archive, the changelog and the commit log. Found:

| # | Statement | Where the repository quotes it |
| --- | --- | --- |
| FD1 | Fire has "two mechanics, Scorching and Burnout". | `src/Sim/Factions/Fire/README.md` |
| FD2 | Scorching "damages and slows". | `data/tuning/terrain.json`, Source of `ground_scorched_speed_multiplier` |
| FD3 | "Skai fly over it, water floods it, earth raises it, and later fire scorches it." | `decisions/ADR-006-terrain-model.md` |
| FD4 | "Scorch boils shallow water dry"; "fire boils shallow to dry and deep to shallow". | ADR-006 (alternatives); `specs/flooding.md` section 8 |
| FD5 | Look: "plasma and magma forges"; "obsidian black, ember orange"; "magma channels, vents, heat shimmer"; "jagged, top-heavy"; red is reserved for Fire. | `art/CONCEPT_BRIEF.md` |
| FD6 | Phase 6: "Fire faction, 2+ months after a stable full release, fourth faction, four new matchups"; Fire concept art during early access; not yet drawn. | `archive/2026-11-16-duplicate-build/DEVELOPMENT_PLAN_revision_2.md`; `CONCEPT_BRIEF.md` |
| FD7 | (code, not design) `SurfaceState.Scorched` and `ground_scorched_speed_multiplier` 1.0 exist as Phase 6 placeholders. | `src/Sim/Terrain/TerrainTile.cs`, `data/tuning/terrain.json` |

**Not found:** any Fire unit, building or HQ name; any rule for Burnout beyond its name; any number. Q-1 asks for the text; Q-2 for the roster; Q-3 for Burnout.

### 1.2 How Fire plays (proposal on FD1 to FD5; Q-10)

- **Hits hard, up close; wears the ground down.** Fire's melee splash frame is the backbone (it walks through domes, as Earth's Bruiser does), with ranged frames for air and reach. Mobile frames move 1.8 to 2.6 tiles/s: faster than Earth, slower than Skai.
- **Scorching (FD2, FD3, FD4).** Ground hit by Fire's scorching weapons burns for a while: enemies standing on it are slowed and take a small burn, and shallow water on it boils away. It is passive, so the skirmish AI uses it without any AI code (lesson 2).
- **Burnout (FD1).** Unknown. Not built (Q-3).
- **Matchups (four new: Fire against Skai, Water, Earth, and the mirror).** Against Water: scorch boils the flood Water stands on. Against Earth: two ground armies; Earth's Attunement does not see burn (it is not a combat hit, 2.4). Against Skai: flyers ignore scorched ground, so Fire must answer air with guns (lesson 3).

### 1.3 Lessons from Earth (applied in this spec)

1. **The plan's composition is mostly overridden.** With `use_counter_mix` on (and `use_predictor_mix`, both on in `aggressive_s5`), `AiCounter.Mix` keeps only `1 - counter_weight` = 30 percent of the plan's weights once 8 supply of enemy army is known (`counter_full_confidence_supply`); the rest goes to whichever pool unit scores best (`reports/earth_e4/README.md`: 46 Lancers to 29 Bruisers against a 55/5/5 plan). So the Fire plan's weights are written as the opening and floor of the mix, not the mix itself, and the one property that must survive the override, anti-air coverage, is enforced by a new plan-level rule applied **after** the mix (AI-1 in F4), not by weights.
2. **The Earth AI never used Recasting or raised ground: no AI code issues them.** Fire's only built mechanic, Scorching, is passive (it rides on ordinary shots), so the AI and `--fights` both exercise it with no AI code. Fire has no active ability in this spec; if the Burnout text (Q-3) describes one, the package that builds it must also give the AI a rule that issues it, or say in its first line that the AI does not use it.
3. **Earth lost 72 of 72 AI games to Skai while passing every fight bar**, with an air and worker-loss signature (about 19 Roc Riders and about 32 Earth workers lost per game). Fight-tool margins cannot see that. Package F-M therefore has bars fixed now that only AI games can pass: anti-air share of what the AI trains (FB-7), Fire workers lost (FB-8), and a win band in both cross-faction cells (FB-9). Toward them the spec gives: two of three plan units hit air, the AI-1 anti-air floor, an HQ and a static defence that hit air.
4. **Abilities keyed to unit ID reset when a unit is replaced** (a recast Guardian lost its raise cooldown). Scorch state is keyed by tile and team, never by unit ID, so no unit replacement can reset it. Any Burnout state keyed by unit ID must state what happens on replacement (Q-3).
5. **A plan in `aggressive_s5` must be copied into the candidate profiles** `aggressive_s5_e`, `_kite`, `_mid`, `_s`, `_fp2` and `_rr` (the seven profiles that carry an `earth` block today), and inventory tests grow (`SkirmishAiTests` faction count, `AiOpeningTests` opening list, `FightTests.Sweep_IsDeterministic` floor trials, and the data inventories E1 had to extend). F1 and F4 list them.

---

## 2. The mechanic: Scorching (`IFactionMechanic`, ID `scorching`)

Files in `rts/src/Sim/Factions/Fire/`: `ScorchingMechanic.cs`, `ScorchedTile.cs`, `ScorchRequest.cs`, `ScorchingEvents.cs`; `Data/Tuning/FireTuning.cs`. Registered in `Factions/BuiltInMechanics.cs` (one line in `RegisterAll`). No command, codec or script parser: Scorching is passive, so `ScriptParsers`, the codec registry, `MessageCodec.ProtocolVersion` (3) and `ReplayFormat.CurrentVersion` (2) are unchanged. `README.md` there is replaced.

**Fire unit:** a unit whose owner's faction has `mechanic_id` equal to the mechanic's `Id` (`sim.Players.TryGet(owner)`, then the faction's `MechanicId`), as `TailoringMechanic.IsTailoringUnit`.

**Why scorch lives in the mechanic, not in `TerrainTile.Surface`.** ADR-006 reserved `SurfaceState.Scorched`. But every surface change advances `TerrainGrid.Version` (`TerrainGrid.Replace`), which drops every cached flow field, and Scorching changes tiles on most Fire shots: dozens of rebuilds a second in a fight (E5 measured one rebuild of every requested goal per raise). Scorch also needs a team per tile, which `TerrainTile` does not hold. So the scorched set is mechanic state, `Surface` stays as it is, the terrain key `ground_scorched_speed_multiplier` stays 1.0 and unused, and Unity draws scorch from the mechanic's query (2.6). Q-8 asks whether to amend ADR-006; default: yes, a one-line amendment when F2 merges.

### 2.1 Step order

| Step (`Simulation.cs` header) | What Scorching does |
| --- | --- |
| 5 movement | `ISpeedModifier.SpeedMultiplier` (Id `scorching`; ordinal after `cycle`, `economy.carrying`, `momentum`, before `tailoring`): enemy slow on scorched tiles (2.3) |
| 6c combat, at each shot | `IShotFiredHook.OnShotFired` (core change FC-1): a shot from a listed Fire unit appends a `ScorchRequest` to the mechanic's buffer |
| 8 mechanics | `OnTick` after `flooding` and `momentum`, before `tailoring` (ordinal): 8.1 apply the buffered requests (scorch, boil), 8.2 fade expired tiles, 8.3 burn, 8.4 empty the buffer |
| 11 hash | `WriteHash` (2.5) |

### 2.2 Scorching a tile

**Who scorches:** units whose definition ID is in `scorch_units` (fire.json), owned by a player whose faction's `mechanic_id` is `scorching`. Default list: the brawler, artillery and capstone frames (section 3), the three splash weapons.

**At fire time (6c, FC-1).** `OnShotFired(sim, attacker, target, weapon)` is called once per shot that is not fully absorbed by a dome (2.2 rule of FC-1). The mechanic appends `ScorchRequest(team, owner, tile)` when all hold: the attacker is a Fire unit; its definition ID is in `scorch_units`; its owner has a valid team; the target's effective layer is not Air. `tile = sim.Terrain.TileOf(target.Position)` (the target's position at fire time). The buffer is a `List<ScorchRequest>`; its order is call order, which is fixed (6c visits units in ascending ID, `CombatSystem.Step`). The hook writes nothing else.

**Apply (8.1).** For each request in buffer order: every on-map tile within Chebyshev `scorch_radius_tiles` of `tile`, in ascending tile index, with `Blockers == None` and no resource field on it (`sim.Map.ResourceFields`, as the raise rule), is set in `SortedDictionary<int, ScorchedTile> _scorched` to `Team` = the request's team, `Expiry` = tick + `durationTicks`. A tile already scorched (by any team) is overwritten: within one tick, the later request in buffer order wins, so the attacker with the higher ID decides a tie (Q-9). Then the boil rule runs on that tile when `scorch_boils_water` is true:
- depth class 1 (shallow; `TerrainGrid.DepthClass`): `TerrainGrid.SetWater(sim, i, Fix64.Zero, TeamId.None)`;
- depth class 2 (deep): `TerrainGrid.SetWaterDepth(sim, i, scorch_boil_deep_remaining_depth)` (keeps the water's team).
Each tile collects at most one `GroundScorchedEvent` entry per tick (2.6). Boil runs once per request that touches the tile, so a tile two requests touch in one tick boils twice (deep to shallow, then shallow to dry). Boiling uses the core water mutators only; it names no other mechanic. The flooding mechanic refills from its sources at its next update (it targets a volume, `flooding.md` 3), so boiling is a soak on Water's flood, not a permanent drain.

**Fade (8.2).** Every `_scorched` tile with `Expiry <= tick`, ascending index, is removed; one `ScorchFadedEvent` per tick with the removed indices (ascending) when any were removed. A tile scorched on tick T with duration D fades on T + D unless re-scorched.

**Derived values** (not hashed): `durationTicks = max(1, SecondsToTicks(scorch_duration_seconds))`; `burnIntervalTicks = max(1, SecondsToTicks(scorch_burn_interval_seconds))`.

### 2.3 The slow

The mechanic is an `ISpeedModifier` (registered in `OnMatchStart`, as Momentum and Tailoring). `SpeedMultiplier(sim, unit)` returns `scorch_enemy_speed_multiplier` when: the unit's effective layer is Ground or Water; its owner has a team; the tile under its centre (`TileOf(unit.Position)`) is in `_scorched`; and that tile's `Team` is not the unit's team. Otherwise `One`. Own and allied units are not slowed; flyers are not slowed; a grounded flyer is (its effective layer is Ground). It is per unit, so enemies do not path around scorch. It multiplies with the water slow and Tailoring's raised-ground slow (a tile can be both raised and scorched: the two mechanics keep separate tile sets).

### 2.4 The burn

**8.3, on ticks where `tick % burnIntervalTicks == 0`.** Every live unit, ascending ID, that meets all of: effective layer Ground or Water; owner has a team; not a structure (footprint 0) and not an HQ (`Definition.Hq == null`); not under construction; not invulnerable; its centre tile is in `_scorched` with a `Team` that is not its team; health above `scorch_burn_min_health`. Its health becomes `Fix64.Max(scorch_burn_min_health, health - scorch_burn_damage)`, followed by `UnitDamagedEvent(tick, EntityId.None, unit.Id, before - after, after)`.

- **Burn never kills** (default, Q-5): it stops at `scorch_burn_min_health` (1 health point). This is the Planetary Cycle quake's pattern (`CycleSystem.QuakeDamage`: floor, event with attacker `None`), so it needs no core change and no kill-credit rule. Fire's weapons finish what burn softens.
- **Burn is not a combat hit:** no damage table, no dome, no incoming-hit hook, so Earth's Attunement never sees it (the Earth spec says the same of quake damage). It ignores armour on purpose; `scorch_burn_damage` is the whole number.
- Workers are burned (they are mobile ground units). Resource-field tiles are never scorched, so a worker standing on its field is safe; one walking across scorched ground is not.

### 2.5 State hash

`ScorchingMechanic.WriteHash`, in order: `_scorched` count, then per tile ascending: index (int), team (byte), expiry (int); then the request buffer count (always 0 at hash time: filled in 6c, emptied in 8.4). No per-unit state exists. `HashCoverageTests` has no Fire player (as it had none for Tailoring, E2 deviation 8), so F2's own test S-14 flips each field.

### 2.6 Events and queries

**Events** (`ScorchingEvents.cs`):
- `GroundScorchedEvent(tick, TeamId team, IReadOnlyList<int> tiles)`, kind `ground_scorched`: one per (tick, team) with at least one tile set or refreshed in 8.1, teams ascending, tiles ascending and unique.
- `ScorchFadedEvent(tick, IReadOnlyList<int> tiles)`, kind `scorch_faded`.
- Boiled water reports itself through the `TerrainChangedEvent` that `SetWater` already emits; burn through `UnitDamagedEvent` with attacker `None`.

**Queries:** `TryGetScorch(int tileIndex, out TeamId team, out int expiryTick)`; `ScorchedTileCount`. Both read-only (lists handed out are read-only views, as E2's `TryGetAttunement` fix S2).

### 2.7 Tuning keys (`rts/data/tuning/fire.json`, typed by `Data/Tuning/FireTuning.cs`)

All keys are added in F1, so F2 moves no digest. Loader: `DataValidationException` naming file and key; `FireTuning.CheckReferences` (called by `DataLoader` after its own checks, as `EarthTuning.CheckReferences`): every `scorch_units` ID exists, is a mobile unit (speed above 0, footprint 0) with a weapon, and belongs to a faction whose `mechanic_id` is `scorching`; `scorch_boil_deep_remaining_depth` is below `terrain.json` `deep_water_depth_threshold` and a whole number of 1/256 depth units (the flood's drop size; checked as `value x 256` having no fraction bits).

| Key | Unit | Range | Value | Source |
| --- | --- | --- | --- | --- |
| `scorch_units` | unit IDs | 0 to 8 mobile armed units of a `scorching` faction | brawler, artillery, capstone frames (IDs per Q-2) | placeholder (Q-4) |
| `scorch_radius_tiles` | tiles, Chebyshev | 0 to 2 | 0 (the target's tile only) | placeholder (Q-6) |
| `scorch_duration_seconds` | seconds | 1 to 60 | 8 | placeholder (Q-6) |
| `scorch_enemy_speed_multiplier` | multiplier of speed | 0.1 to 1 | 0.8 | FD2 ("slows"); placeholder |
| `scorch_burn_damage` | health points per application | 0 to 50 | 1 | FD2 ("damages"); placeholder |
| `scorch_burn_interval_seconds` | seconds | 0.05 to 10 | 1 | placeholder |
| `scorch_burn_min_health` | health points | 1 to 1000 | 1 | placeholder (Q-5) |
| `scorch_boils_water` | boolean | true, false | true | FD4 |
| `scorch_boil_deep_remaining_depth` | depth units | above 0, below `deep_water_depth_threshold` (0.5 shipped), multiple of 1/256 | 0.25 | FD4 ("deep to shallow"); placeholder (Q-7) |
| `scorch_display_name` | text | 1 to 40 characters | "Scorching" | FD1 |
| `scorch_description` | text | 1 to 200 characters | "Ground hit by heavy fire weapons burns for a while: enemies on it are slowed and singed, and shallow water on it boils away." | placeholder |

Comment line per key, for example: `// Speed multiplier for enemy ground and water units standing on a tile this team scorched. Unit: multiplier of base speed. Range: 0.1 to 1. Source: fire_faction.md 2.7 (design: Scorching "damages and slows"); placeholder.`

No Burnout key exists until Q-3 is answered.

### 2.8 Interactions

- **Flooding:** boil (2.2); scorched tiles still accept water (ADR-006: "a scorched tile can still be flooded"); Water's units on a scorched water tile are slowed and burned (effective layer Water).
- **Tailoring:** raised and scorched coexist; slows multiply; burn never attunes; a scorched tile can be raised (raising checks `Surface == Dry`, which scorch never changes).
- **Momentum:** a Skai ground unit slowed by scorch is "slowed" only if the status system slows it; the scorch multiplier is a speed modifier, not the Slowed status, so Momentum is not reset by it (Momentum reads statuses, `momentum.md` 4).
- **Statuses and grounding:** flyers are untouched until grounded; a grounded flyer on scorched ground is slowed and burned.
- **Cycles:** Windstorm cuts ground ranged range as for everyone; quake damage and burn both floor and never kill.
- **Walls, gates, buildings:** blocked tiles are never scorched, so buildings never burn (also excluded by rule).
- **Fog:** scorch is global map state like floods and raises; nothing is hidden or revealed by it.
- **Determinism:** no random draws; buffer in fixed call order; tiles ascending; units ascending; Fix64 and int only; the burn phase is the global tick modulo a derived interval.
