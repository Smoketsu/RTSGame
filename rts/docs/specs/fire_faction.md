<!-- rts/docs/specs/fire_faction.md -->
<!-- Build spec for the Fire faction (Phase 6), revision 2: the named roster of P-008 on the measured frames of revision 1, Scorching as an IFactionMechanic plug-in with ID "scorching", Burnout as an active unit ability (command burnout) in the same mechanic, one faction-neutral core hook, build packages F0 to F4 with acceptance tests (F4 includes the AI's use of Burnout through one generic ability-use path), the measurement package F-M with bars fixed before any run, the headless playable-build check F-P and the PC-session hand-off F-U. Questions are decided by the coordinator under the developer's 3 Dec delegation, except art. Every number not given by the design doc is a placeholder. Part of rts/docs/specs (index: README.md); built by Sonnet builders, each Sim and AI package reviewed by the sim-reviewer. -->
# Spec: the Fire faction (mechanic ID `scorching`)

**Revision 2, 3 Dec 2026**, against `main` at `245cd42`. Coordinator's calls, developer delegated: on 3 Dec 2026 the developer told the coordinator to work autonomously to get Fire implemented, to give the AI use of every Fire and Earth ability, and to end in a playable build that the developer will test. Every question of revision 1 is decided under that delegation (section 7, each marked "decided by coordinator, 3 Dec") except art, which stays with the developer; the developer reviews the result at the playtest. Changes from revision 1:
- Q-1 decided: the design doc's Fire text is in neither the repository nor the developer's Drive (checked by the coordinator, 3 Dec); Fire is built on the fragments of 1.1 and on P-008.
- Q-2 decided: the roster of `proposals/P-008-fire-roster-and-burnout.md`, one named unit per measured frame; section 3 now uses real unit IDs. No number changed, so no re-measurement: the tables of section 4 and `reports/fire_spec/` still hold.
- Q-3 decided: Burnout is an active unit ability (P-008 section 2), specified in full in section 2b and built in F3. Its tuning keys are written in F1, so Fire's data moves the content digest once.
- F4 gains rule BU (the AI casts Burnout) on one generic ability-use path with per-faction data, compatible with `specs/ai_earth_abilities.md`.
- F-M keeps its bars (fixed before measurement) and adds FB-11 (Burnout used); the bars gate calling Fire balanced, not the playable build. New package F-P (headless playable-build check). F-U lists what the PC session needs.

**Revision 1, 3 Dec 2026**, against `main` at `7c0200a` (measurements on `31491f6`). Template: `specs/earth_faction.md` revision 2.1 and what its build reports (`reports/earth_e1` to `earth_e5`, `earth_first`) found.

**Ground rules.** Data-driven: every number is in `rts/data` (unit files, `tuning/fire.json`, AI profiles), each with the CLAUDE.md comment line, and every number the design doc does not give is a **placeholder**. The core never names Fire: the mechanic compares its own ID with the owner's faction `mechanic_id`, as Momentum and Tailoring do, and is registered only in `Factions/BuiltInMechanics.cs`. Determinism: `Fix64` and integers only, sorted-ID iteration, no random draws, a stated order and tie-break for every loop.

**What this spec settles.** Everything needed for a playable Fire build: the roster (section 3, from P-008), Scorching (section 2), Burnout (section 2b), the AI plan and its use of Burnout (F4), and the checks (F-M, F-P). It does not settle art (Q-16).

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

**Not found:** any Fire unit, building or HQ name; any rule for Burnout beyond its name; any number. The coordinator also checked the developer's Drive (3 Dec): not there either. Decided by coordinator, 3 Dec: the roster and Burnout come from P-008 (Q-1 to Q-3).

### 1.2 How Fire plays (proposal on FD1 to FD5; Q-10)

- **Hits hard, up close; wears the ground down.** Fire's melee splash frame is the backbone (it walks through domes, as Earth's Bruiser does), with ranged frames for air and reach. Mobile frames move 1.8 to 2.6 tiles/s: faster than Earth, slower than Skai.
- **Scorching (FD2, FD3, FD4).** Ground hit by Fire's scorching weapons burns for a while: enemies standing on it are slowed and take a small burn, and shallow water on it boils away. It is passive, so the skirmish AI uses it without any AI code (lesson 2).
- **Burnout (FD1; P-008).** An active unit ability: a Fire combat unit pays a quarter of its maximum health to run hot for 6 s (faster, harder hitting, and its shots scorch), then waits 30 s. It is Fire's button to press, and the AI presses it (rule BU, F4).
- **Matchups (four new: Fire against Skai, Water, Earth, and the mirror).** Against Water: scorch boils the flood Water stands on. Against Earth: two ground armies; Earth's Attunement does not see burn (it is not a combat hit, 2.4). Against Skai: flyers ignore scorched ground, so Fire must answer air with guns (lesson 3).

### 1.3 Lessons from Earth (applied in this spec)

1. **The plan's composition is mostly overridden.** With `use_counter_mix` on (and `use_predictor_mix`, both on in `aggressive_s5`), `AiCounter.Mix` keeps only `1 - counter_weight` = 30 percent of the plan's weights once 8 supply of enemy army is known (`counter_full_confidence_supply`); the rest goes to whichever pool unit scores best (`reports/earth_e4/README.md`: 46 Lancers to 29 Bruisers against a 55/5/5 plan). So the Fire plan's weights are written as the opening and floor of the mix, not the mix itself, and the one property that must survive the override, anti-air coverage, is enforced by a new plan-level rule applied **after** the mix (AI-1 in F4), not by weights.
2. **The Earth AI never used Recasting or raised ground: no AI code issues them.** Scorching is passive (it rides on ordinary shots), so the AI and `--fights` exercise it with no AI code. Burnout is active, so F4 adds rule BU that issues it, and F-M and F-P check that it is used (FB-11, P-4). `--fights` issues no commands, so the fight tables never include Burnout.
3. **Earth lost 72 of 72 AI games to Skai while passing every fight bar**, with an air and worker-loss signature (about 19 Roc Riders and about 32 Earth workers lost per game). Fight-tool margins cannot see that. Package F-M therefore has bars fixed now that only AI games can pass: anti-air share of what the AI trains (FB-7), Fire workers lost (FB-8), and a win band in both cross-faction cells (FB-9). Toward them the spec gives: two of three plan units hit air, the AI-1 anti-air floor, an HQ and a static defence that hit air.
4. **Abilities keyed to unit ID reset when a unit is replaced** (a recast Guardian lost its raise cooldown). Scorch state is keyed by tile and team, so no unit replacement can reset it. Burnout state is keyed by unit ID, and 2b.6 states the replacement rule: Fire has no replacement path, a fresh Burnout costs a whole new unit, and any later replacement path must carry the entry to the new ID.
5. **A plan in `aggressive_s5` must be copied into the candidate profiles** `aggressive_s5_e`, `_kite`, `_mid`, `_s`, `_fp2` and `_rr` (the seven profiles that carry an `earth` block today), and inventory tests grow (`SkirmishAiTests` faction count, `AiOpeningTests` opening list, `FightTests.Sweep_IsDeterministic` floor trials, and the data inventories E1 had to extend). F1 and F4 list them.

---

## 2. The mechanic: Scorching (`IFactionMechanic`, ID `scorching`)

Files in `rts/src/Sim/Factions/Fire/`: `ScorchingMechanic.cs`, `ScorchedTile.cs`, `ScorchRequest.cs`, `ScorchingEvents.cs`; for Burnout (2b) `BurnoutState.cs`, `BurnoutCommand.cs`, `BurnoutCodec.cs`, `BurnoutScriptParser.cs`, `BurnoutEvents.cs`; `Data/Tuning/FireTuning.cs`. Registered in `Factions/BuiltInMechanics.cs`: the mechanic (one line in `RegisterAll`), and in F3 the codec (`RegisterCodecs`) and the script parser (`ScriptParsers`, kept sorted by `Type` ordinal: `burnout`, `cast_wave`, `raise_ground`, `recast_unit`). Scorching itself is passive and adds no command. `README.md` there is replaced.

**Fire unit:** a unit whose owner's faction has `mechanic_id` equal to the mechanic's `Id` (`sim.Players.TryGet(owner)`, then the faction's `MechanicId`), as `TailoringMechanic.IsTailoringUnit`.

**Why scorch lives in the mechanic, not in `TerrainTile.Surface`.** ADR-006 reserved `SurfaceState.Scorched`. But every surface change advances `TerrainGrid.Version` (`TerrainGrid.Replace`), which drops every cached flow field, and Scorching changes tiles on most Fire shots: dozens of rebuilds a second in a fight (E5 measured one rebuild of every requested goal per raise). Scorch also needs a team per tile, which `TerrainTile` does not hold. So the scorched set is mechanic state, `Surface` stays as it is, the terrain key `ground_scorched_speed_multiplier` stays 1.0 and unused, and Unity draws scorch from the mechanic's query (2.6). Q-8, decided by coordinator, 3 Dec: the coordinator adds a one-line amendment to ADR-006 when F2 merges.

### 2.1 Step order

| Step (`Simulation.cs` header) | What Scorching does |
| --- | --- |
| 2 commands | `burnout` (2b.2): validate, pay health, open the burst, start the cooldown |
| 5 movement | `ISpeedModifier.SpeedMultiplier` (Id `scorching`; ordinal after `cycle`, `economy.carrying`, `momentum`, before `tailoring`): enemy slow on scorched tiles (2.3) times the Burnout speed multiplier for a burning unit (2b.3) |
| 6c combat, at fire time | `IDamageModifier.OutgoingDamageMultiplier` (Id `scorching`; ordinal after `cycle`, `momentum`): Burnout damage multiplier for a burning attacker (2b.3) |
| 6c combat, at each shot | `IShotFiredHook.OnShotFired` (core change FC-1): a shot from a listed Fire unit, or from a burning one (2b.3), appends a `ScorchRequest` to the mechanic's buffer |
| 8 mechanics | `OnTick` after `flooding` and `momentum`, before `tailoring` (ordinal): 8.1 apply the buffered requests (scorch, boil), 8.2 fade expired tiles, 8.3 burn, 8.4 empty the buffer, 8.5 Burnout bookkeeping (2b.4) |
| 11 hash | `WriteHash` (2.5) |

### 2.2 Scorching a tile

**Who scorches:** units whose definition ID is in `scorch_units` (fire.json), owned by a player whose faction's `mechanic_id` is `scorching`. Default list: `fire.slagfist`, `fire.magma_mortar`, `fire.pyroclast` (section 3), the three splash weapons. A burning unit (2b) also scorches, whatever its definition.

**At fire time (6c, FC-1).** `OnShotFired(sim, attacker, target, weapon)` is called once per shot that is not fully absorbed by a dome (section 5, FC-1). The mechanic appends `ScorchRequest(team, owner, tile)` when all hold: the attacker is a Fire unit; its definition ID is in `scorch_units`, or it is burning (`IsBurning`, 2b.3); its owner has a valid team; the target's effective layer is not Air. `tile = sim.Terrain.TileOf(target.Position)` (the target's position at fire time). The buffer is a `List<ScorchRequest>`; its order is call order, which is fixed (6c visits units in ascending ID, `CombatSystem.Step`). The hook writes nothing else.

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

`ScorchingMechanic.WriteHash`, in order: `_scorched` count, then per tile ascending: index (int), team (byte), expiry (int); then the request buffer count (always 0 at hash time: filled in 6c, emptied in 8.4); then the Burnout entry count, then per entry ascending entity ID: ID, `EndTick` (int), `ReadyTick` (int) (2b.5). The F1 shell already writes the three counts (0, 0, 0), so F2 and F3 fill the layout without changing it. `HashCoverageTests` has no Fire player (as it had none for Tailoring, E2 deviation 8), so F2's test S-14 and F3's test B-13 flip each field.

### 2.6 Events and queries

**Events** (`ScorchingEvents.cs`):
- `GroundScorchedEvent(tick, TeamId team, IReadOnlyList<int> tiles)`, kind `ground_scorched`: one per (tick, team) with at least one tile set or refreshed in 8.1, teams ascending, tiles ascending and unique.
- `ScorchFadedEvent(tick, IReadOnlyList<int> tiles)`, kind `scorch_faded`.
- Boiled water reports itself through the `TerrainChangedEvent` that `SetWater` already emits; burn through `UnitDamagedEvent` with attacker `None`.

**Queries:** `TryGetScorch(int tileIndex, out TeamId team, out int expiryTick)`; `ScorchedTileCount`. Both read-only (lists handed out are read-only views, as E2's `TryGetAttunement` fix S2).

### 2.7 Tuning keys (`rts/data/tuning/fire.json`, typed by `Data/Tuning/FireTuning.cs`)

All keys of this table and of 2b.7 are added in F1, so neither F2 nor F3 moves the content digest. Loader: `DataValidationException` naming file and key; `FireTuning.CheckReferences` (called by `DataLoader` after its own checks, as `EarthTuning.CheckReferences`): every `scorch_units` ID exists, is a mobile unit (speed above 0, footprint 0) with a weapon, and belongs to a faction whose `mechanic_id` is `scorching`; `scorch_boil_deep_remaining_depth` is below `terrain.json` `deep_water_depth_threshold` and a whole number of 1/256 depth units (the flood's drop size; checked as `value x 256` having no fraction bits).

| Key | Unit | Range | Value | Source |
| --- | --- | --- | --- | --- |
| `scorch_units` | unit IDs | 0 to 8 mobile armed units of a `scorching` faction | `["fire.magma_mortar", "fire.pyroclast", "fire.slagfist"]` (ordinal) | placeholder (Q-4) |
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

The Burnout keys are in 2b.7 (same file, same loader).

### 2.8 Interactions

- **Flooding:** boil (2.2); scorched tiles still accept water (ADR-006: "a scorched tile can still be flooded"); Water's units on a scorched water tile are slowed and burned (effective layer Water).
- **Tailoring:** raised and scorched coexist; slows multiply; burn never attunes; a scorched tile can be raised (raising checks `Surface == Dry`, which scorch never changes).
- **Momentum:** a Skai ground unit slowed by scorch is "slowed" only if the status system slows it; the scorch multiplier is a speed modifier, not the Slowed status, so Momentum is not reset by it (Momentum reads statuses, `momentum.md` 4).
- **Statuses and grounding:** flyers are untouched until grounded; a grounded flyer on scorched ground is slowed and burned.
- **Cycles:** Windstorm cuts ground ranged range as for everyone; quake damage and burn both floor and never kill.
- **Walls, gates, buildings:** blocked tiles are never scorched, so buildings never burn (also excluded by rule).
- **Fog:** scorch is global map state like floods and raises; nothing is hidden or revealed by it.
- **Determinism:** no random draws; buffer in fixed call order; tiles ascending; units ascending; Fix64 and int only; the burn phase is the global tick modulo a derived interval.

---

## 2b. Burnout (active unit ability, command `burnout`; P-008 section 2)

Burnout lives in `ScorchingMechanic` (one mechanic per faction; the mechanic ID stays `scorching`). Built in F3; its keys are in F1's data.

### 2b.1 Definitions

- **Burnout unit:** a live unit whose owner's faction has `mechanic_id` `scorching` and whose definition ID is in `burnout_units`. Query `CanBurnout(Simulation sim, Unit unit) -> bool` (public, read-only; the AI view and Unity read it).
- **Derived values** (not hashed; computed in `OnMatchStart` with `sim.Clock.SecondsToTicks`): `burnDurationTicks = max(1, SecondsToTicks(burnout_duration_seconds))`; `burnCooldownTicks = max(burnDurationTicks, SecondsToTicks(burnout_cooldown_seconds))`. At 20 ticks/s with the defaults: 120 and 600.
- **Health cost** of a unit: `cost = unit.Definition.MaxHealth * burnout_health_cost_fraction` (one `Fix64` multiplication). Slagfist: 135 x 0.25 = 33.75.
- **State** (`BurnoutState.cs`, a sealed class with two int fields): `EndTick` (ticks; the first tick on which the burst no longer applies; range cast tick + 1 upward) and `ReadyTick` (ticks; the first tick on which another cast is accepted; range `EndTick` upward). Held in `SortedDictionary<EntityId, BurnoutState> _burnout`. A unit **is burning** on tick t when it has an entry and `t < EndTick`.
- Queries: `TryGetBurnout(EntityId id, out int endTick, out int readyTick) -> bool` (public, read-only; false when there is no entry: never cast, or dropped); `IsBurning(Simulation sim, Unit unit) -> bool` (internal: entry present and `sim.Clock.Tick < EndTick`); `BurnoutHealthCost(Unit unit) -> Fix64` (public, read-only: the cost above).

### 2b.2 The command (step 2)

`BurnoutCommand(int tick, PlayerId issuer, uint sequence, EntityId unit)`, `KindName` "burnout", namespace `Rts.Sim.Factions.Fire`: the shape of `RaiseGroundCommand` without a target. `Apply` checks, in this order, and rejects with the first that fails:

| # | Reason | Fails when |
| --- | --- | --- |
| 1 | `unknown_unit` | the unit is not live (`sim.Units.TryGet` false, or health at or below 0) |
| 2 | `not_owner` | `Issuer.IsValid` and the unit's owner is not the issuer (an invalid issuer skips the check, as in `raise_ground`) |
| 3 | `no_ability` | the match has no mechanic under `ScorchingMechanic.MechanicId`, or `CanBurnout` is false |
| 4 | `under_construction` | the unit is under construction |
| 5 | `on_cooldown` | the unit has an entry and `sim.Clock.Tick < ReadyTick` (this also covers "already burning", because `ReadyTick >= EndTick`) |
| 6 | `insufficient_health` | `unit.Health <= cost` (Burnout never kills its own unit) |

On success the mechanic's `internal void StartBurnout(Simulation sim, Unit unit)` runs, at tick T, in this order:
1. `before = unit.Health`; `unit.SetHealth(before - cost)`; `UnitDamagedEvent(T, EntityId.None, unit.Id, cost, unit.Health)`. Attacker `None`, as quake damage and burn: the AI's defence code skips it (`SkirmishAiController`), Attunement never sees it, and no kill credit is needed because it cannot kill.
2. `_burnout[unit.Id] = new BurnoutState(T + burnDurationTicks, T + burnCooldownTicks)` (an older entry is overwritten; one can exist only with `ReadyTick <= T`).
3. `BurnoutStartedEvent(T, unit.Id, unit.Owner, cost, T + burnDurationTicks, T + burnCooldownTicks)`.

Command `WriteHash`: kind, unit.

**Codec** `BurnoutCodec : CommandCodec<BurnoutCommand>`: writes and reads the unit (`WriteEntityId`, `ReadEntityId`), nothing else. **Script parser** `BurnoutScriptParser : IScriptCommandParser`, `Type` "burnout": `{ "type": "burnout", "unit": <id> }`, `RejectUnknownKeys("type", "tick", "issuer", "sequence", "unit")`, `unit` read with `RequireInt("unit", 1, int.MaxValue)`, as `RaiseGroundScriptParser`. The command inventory grows from 23 to 24 kinds. `MessageCodec.ProtocolVersion` stays 3 and `ReplayFormat.CurrentVersion` stays 2: the precedent of `cast_wave`, `recast_unit` and `raise_ground` (E3 report, coordinator decision: a new kind changes no existing layout, and a build without the codec fails cleanly with "unknown command kind").

### 2b.3 The burst (steps 5 and 6c)

On every tick t with `t < EndTick`, whoever owns the unit now:
- **Speed (step 5):** `SpeedMultiplier(sim, unit)` returns the scorch slow of 2.3 (or `One`) times `burnout_speed_multiplier` (one `Fix64` multiplication, slow first). A burning Fire unit on enemy scorch (mirror) gets both.
- **Damage (step 6c, fire time):** the mechanic is an `IDamageModifier` (Id `scorching`, registered in `OnMatchStart` with `sim.RegisterDamageModifier`; F3). `OutgoingDamageMultiplier(sim, attacker)` returns `burnout_damage_multiplier` when the attacker is burning, else `One`. The core applies it with the other modifiers at fire time, so it covers delayed hits and splash victims of a shot fired while burning, and no shot fired after the burst.
- **Scorch on strikes (step 6c, the shot hook of 2.2):** a burning unit's shot appends a `ScorchRequest` as a `scorch_units` shot does (same other conditions: Fire owner with a valid team, target not airborne). So the Ember Slinger and the Skyburner, which never scorch, scorch while burning.

A unit whose owner changes (team hand-over to a non-Fire teammate) keeps its entry: the burst runs out as normal and the cooldown still counts; it cannot cast again while its owner's faction is not `scorching` (`no_ability`).

### 2b.4 Bookkeeping (step 8.5, after 8.4)

On every tick T, entries in ascending entity ID:
1. If the unit is not live: the entry is removed (no event).
2. Otherwise, if `T == EndTick`: one `BurnoutEndedEvent(T, unit)`.
3. Then, if `T >= ReadyTick`: the entry is removed (absent means ready; `TryGetBurnout` returns false).

Removals are collected in a list and applied after the walk (the 8.3 pattern of `TailoringMechanic`). With `ReadyTick == EndTick`, step 2 reports the end before step 3 removes the entry.

### 2b.5 State hash

Appended to `ScorchingMechanic.WriteHash` after the request-buffer count (2.5): `_burnout.Count`, then per entry ascending ID: ID, `EndTick`, `ReadyTick`. The damage modifier Id joins the core's modifier list, which `Simulation.ComputeStateHash` already writes; that is why F3 re-pins `fire_smoke` and nothing else.

### 2b.6 Replacement and lesson 4

The entry is keyed by entity ID and dropped when that ID leaves the world. Fire has no path that replaces a unit under a new ID: recasting accepts only Tailoring units (`TailoringMechanic`), and no Fire rule removes and re-creates a unit. So a fresh Burnout needs a newly trained unit at full price. **Rule for later work:** any feature that replaces a unit under a new ID must copy its Burnout entry to the new ID in the same step; the sim-reviewer checks this on any such change.

### 2b.7 Tuning keys (`rts/data/tuning/fire.json`, typed by `FireTuning`; written in F1)

Loader checks in `FireTuning.CheckReferences`, in addition to 2.7: every `burnout_units` ID exists, is a mobile unit (speed above 0, footprint 0) with a weapon, belongs to a faction whose `mechanic_id` is `scorching`, and is neither an HQ nor a unit with `can_gather`; `burnout_cooldown_seconds >= burnout_duration_seconds`. Errors are `DataValidationException` naming file and key.

| Key | Unit | Range | Value | Source |
| --- | --- | --- | --- | --- |
| `burnout_units` | unit IDs | 0 to 8 mobile armed non-worker units of a `scorching` faction | `["fire.ember_slinger", "fire.magma_mortar", "fire.pyroclast", "fire.skyburner", "fire.slagfist"]` (ordinal) | P-008; placeholder |
| `burnout_health_cost_fraction` | fraction of maximum health | 0.05 to 0.9 | 0.25 | P-008; placeholder |
| `burnout_duration_seconds` | seconds | 1 to 30 | 6 | P-008; placeholder |
| `burnout_cooldown_seconds` | seconds, counted from the cast | `burnout_duration_seconds` to 300 | 30 | P-008; placeholder |
| `burnout_speed_multiplier` | multiplier of speed | 1 to 3 | 1.3 | P-008; placeholder |
| `burnout_damage_multiplier` | multiplier of outgoing damage | 1 to 4 | 1.5 | P-008; placeholder |
| `burnout_display_name` | text | 1 to 40 characters | "Burnout" | FD1 |
| `burnout_description` | text | 1 to 200 characters | "Burn a quarter of this unit's health to run hot for a few seconds: faster, harder hitting, and its shots scorch the ground." | P-008; placeholder |

Comment line example: `// Share of the unit's maximum health that Burnout costs, taken at the cast; a unit at or below that health cannot cast. Unit: fraction of maximum health. Range: 0.05 to 0.9. Source: fire_faction.md 2b.7 (P-008, adopted 3 Dec); placeholder.`

### 2b.8 Events

- `BurnoutStartedEvent(int tick, EntityId unit, PlayerId owner, Fix64 healthCost, int endTick, int readyTick)`, kind `burnout_started`.
- `BurnoutEndedEvent(int tick, EntityId unit)`, kind `burnout_ended`.
- The health cost is also reported as `UnitDamagedEvent` with attacker `None` (2b.2).

### 2b.9 Interactions

- **Scorching:** strikes of a burning unit scorch (2b.3); nothing else changes.
- **Momentum, Tailoring, cycles:** speed and damage modifiers multiply in ascending Id order, as the core already does; Burnout's health cost is not a combat hit, so Attunement never sees it.
- **Statuses:** a grounded or slowed unit can cast; statuses multiply with the burst as usual.
- **Harness:** `GameTrace` and `SummaryObserver` already treat `UnitDamagedEvent` with attacker `None` as non-combat damage (quake). F4 adds a `burnout` mechanic detector.
- **Determinism:** entries walked in ascending ID; ints and `Fix64` only; no random draws; the cast applies in (issuer, sequence) order in step 2.

---

## 3. Roster (P-008; decided by coordinator, 3 Dec)

The roster of `proposals/P-008-fire-roster-and-burnout.md`: one named unit per measured frame of revision 1, with the frame's numbers unchanged. The frame IDs of `reports/fire_spec/frames.json` (scratch data) map to the shipped IDs below, so every table of section 4 applies to the named unit without a new run. Field meanings, units and comment lines as in the existing unit files (`earth/lancer.json` pattern); each number's comment ends `Source: fire_faction.md 3.1 (measured frame f_<role>, reports/fire_spec); placeholder.` Every number is a placeholder. Files go in `rts/data/units/fire/<name>.json`.

### 3.1 Mobile units (kind unit, layer ground)

| ID (display name; frame) | health | speed t/s | supply | radius t | cost c/r | build s | armour | sight t | weapon: damage, type, range t, cooldown s, hit delay ticks, targets; extras | scorches | Burnout |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `fire.stoker` (Stoker; `f_worker`) | 50 | 2.2 | 1 | 0.35 | 50/0 | 12 | light | 8 | 3, kinetic, 0.3, 1.0, 0, G W; `can_gather` | no | no |
| `fire.ember_slinger` (Ember Slinger; `f_core`) | 100 | 2.6 | 2 | 0.45 | 100/0 | 20 | light | 9 | 9, kinetic, 5, 1.0, 2, G W A | while burning | yes (cost 25) |
| `fire.slagfist` (Slagfist; `f_brawler`) | 135 | 2.6 | 2 | 0.5 | 125/0 | 22 | armoured | 8 | 10, blast, 1 (melee), 1.2, 0, G W; `splash_radius_tiles` 0.75, `structure_damage_multiplier` 0.5 | yes | yes (cost 33.75) |
| `fire.skyburner` (Skyburner; `f_flak`) | 95 | 2.4 | 2 | 0.4 | 100/25 | 22 | light | 10 | 12, blast, 7, 1.0, 2, G W A; `air_damage_multiplier` 1.1 (13.2 against flyers), `structure_damage_multiplier` 0.4 | while burning | yes (cost 23.75) |
| `fire.magma_mortar` (Magma Mortar; `f_artillery`) | 95 | 2.0 | 3 | 0.5 | 150/40 | 30 | light | 10 | 32, blast, 8, 3.0, 2, G W; `splash_radius_tiles` 1.0, `structure_damage_multiplier` 0.5; `requires` `fire.magma_mortar_plans` | yes | yes (cost 23.75) |
| `fire.pyroclast` (Pyroclast; `f_capstone`) | 330 | 1.8 | 4 | 1.0 | 300/80 | 60 | armoured | 11 | 30, blast, 6, 2.0, 2, G W; `splash_radius_tiles` 1.0, `structure_damage_multiplier` 0.5; `requires` `fire.magma_crucible` and `fire.pyroclast_plans` | yes | yes (cost 82.5) |
| `fire.caldera` (Caldera; `f_hq`) | 1600 | 1.2 | 0 | 1.3 | 0/0 | 60 | armoured | 12 | 12, kinetic, 5, 1.0, 2, G W A; `hq`: `is_hq`, `rooted_armour_type` structure, `uprooted_armour_type` armoured, `worker_unit` `fire.stoker` | no | no |

Burnout cost = maximum health x 0.25 (2b.1). For scale: Great Aerie 1500 health and 1.5 tiles/s, Grand Shell 1800 and 1.0, Titan 2000 and 0.8 (Q-12). Two of the three units in the AI mix (Ember Slinger, Skyburner) and the Caldera hit air; the Brazier does too (3.2).

### 3.2 Buildings (kind building, layer ground, footprint 1, speed 0, armour structure, radius 0.5)

| ID (display name; job) | health | cost c/r | build s | sight | supply | keys |
| --- | --- | --- | --- | --- | --- | --- |
| `fire.slag_pit` (Slag Pit; drop-off) | 400 | 100/0 | 20 | 8 | 0 | `is_drop_off` |
| `fire.vent_stack` (Vent Stack; supply) | 350 | 100/0 | 20 | 8 | 0 | `provides_supply` 8 (Q-13) |
| `fire.plasma_forge` (Plasma Forge; production) | 450 | 150/0 | 25 | 8 | 0 | `provides_supply` 8, `trains` `fire.ember_slinger`, `fire.slagfist`, `fire.skyburner`, `fire.magma_mortar`, `fire.pyroclast` |
| `fire.magma_crucible` (Magma Crucible; tech) | 400 | 150/50 | 30 | 8 | 0 | `researches` `fire.magma_mortar_plans`, `fire.pyroclast_plans` |
| `fire.brazier` (Brazier; static defence, hits air) | 300 | 100/0 | 20 | 9 | 1 | `is_static_defence`; weapon 7, kinetic, 7, 1.0, 2, G W A (the Perch Tower's numbers; not measurable in `--fights`) |
| `fire.obsidian_wall` (Obsidian Wall; wall) | 200 | 25/0 | 5 | 3 | 0 | `is_wall` |
| `fire.obsidian_gate` (Obsidian Gate; gate) | 200 | 50/0 | 10 | 3 | 0 | `is_wall`, `is_gate` |

The Caldera trains `fire.stoker` through its `hq.worker_unit` key (the builder copies the HQ block of `earth/titan.json` with Fire IDs and the numbers of 3.1).

Faction file `rts/data/factions/fire.json`: `id` `fire`, `display_name` "Fire" (FD1), `mechanic_id` "scorching", `hq_unit` `fire.caldera`, `units` in the order of 3.1 then 3.2. Add `"scorching"` to the `mechanic_id` comment range of all four existing faction files.

### 3.3 Research (`rts/data/research/fire/`)

| ID (display name) | At | Gates | cost c/r | seconds |
| --- | --- | --- | --- | --- |
| `fire.magma_mortar_plans` (Magma Mortar Plans) | `fire.magma_crucible` | `fire.magma_mortar` | 25/125 | 30 |
| `fire.pyroclast_plans` (Pyroclast Plans) | `fire.magma_crucible` | `fire.pyroclast` (also needs the Magma Crucible standing) | 25/175 | 45 |

Total 50 c, 300 r, 75 s: equal to the Skai, Water and Earth trees (P-007 decision: the same size for every faction; Q-14).

### 3.4 Roles (from the measured tables at 1500; the source of `matchups.json` entries in F-M)

| Unit | Role | Wins (measured) | Loses (measured) |
| --- | --- | --- | --- |
| Ember Slinger | core ranged, hits air | Stormcaller +0.39, Spoutling +0.52; even with Roc (+0.29), Lancer (+0.21) | Pummeler -0.49, Shellback -0.98, Thunderhead -0.67, Siege Beast -0.48 |
| Slagfist | melee holder; ignores domes | Windrunner +0.53, Talon +0.50, Reef Runner +0.51, Pummeler +0.46, Shellback +0.54, Guardian +0.82 | air (cannot hit it), Brinecaster -0.62, Siege Beast -0.65, Leviathan -0.99 |
| Skyburner | anti-air, anti-armour | Roc +0.30, Guardian +0.59, Bruiser +0.38 | light ground (Windrunner -0.44, Reef Runner -0.51, Sentinel -0.42), Shellback -0.78 |
| Magma Mortar | long-range splash | Windrunner +0.41, Spoutling +0.57, Pummeler +0.38 | air, Shellback -0.97, Siege Beast -0.53 |
| Pyroclast | heavy splash walker | Windrunner +0.37, Reef Runner +0.43 | air, Shellback -0.98, Lancer -0.52 |
| Brazier | static anti-air and anti-ground | not measurable in `--fights` (mobile units only) | |

In sections 4 and 5 below, which are revision 1's measurement record, the frame names map as: core = Ember Slinger, brawler = Slagfist, flak = Skyburner, artillery = Magma Mortar, capstone = Pyroclast, worker = Stoker, HQ = Caldera, static defence = Brazier.

---

## 4. Measured balance (no Scorching, no Burnout)

**Revision 2: not re-measured.** No unit number changed from revision 1's frames (section 3 is the frames under P-008 names), so the tables below and `reports/fire_spec/` stand as the record. Burnout cannot be measured with `--fights` (the fight tool issues no commands); the AI games of F-M and F-P are where it is seen. Frame names below map to units as stated at the end of 3.4.

### 4.1 Method

`dotnet run --project rts/tools/BalanceHarness -c Release -- --data <scratch>/data --fights --fight-settings <scratch>/data/scripts/fights/fire_scratch.json`, on scratch data made by `reports/fire_spec/gen.py`: `rts/data` plus a Fire faction with `mechanic_id` "none" (loads without code) holding the frames of `frames.json`. Settings: `earth_faction.json` with the five Fire combat frames added to its 16 `units`, the composition `fire_ai_mix` (8 brawler, 3 flak, 2 core; value 1575, 26 supply, 10 of it able to hit air) added to its three, and one flat case at 750 and 1500. Base seed 20261118, the sweep default the Earth spec and E-M used; fights are deterministic, so no new seed was needed. Margin = Fire's value left minus the enemy's (fractions of start value), mean of both seats, range -1 to +1. Bold = beyond ±0.35; "m" = mismatched values (left out of the tool's checks). W/L counts single fights over both values. Ten rounds of scratch variants led here; `reports/fire_spec/README.md` says what each taught. The full record is `reports/fire_spec/sweep/` and `tables.md`.

### 4.2 Results

Flat 1500 (the rule value):

| Fire \ enemy | Windrunner | Talon | Stormcaller | Roc | Thunderhead | Reef Runner | Pummeler | Shellback | Spoutling | Brinecaster | Leviathan | Sentinel | Bruiser | Lancer | Guardian | Siege Beast | Skai mix | Water mix | Earth mix | W/L |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| core | +0.23 | +0.32 | **+0.39** | +0.29 | **-0.67** | +0.15 | **-0.49** | **-0.98** | **+0.52** | -0.03 | **-0.93** | +0.22 | -0.27 | +0.21 | +0.25 | **-0.48** | -0.05 | **-0.74** | **-0.46** | 20/18 |
| brawler | **+0.53** | **+0.50** | -0.23 | **-1.00** | **-1.00** | **+0.51** | **+0.46** | **+0.54** | **+0.44** | **-0.62** | **-0.99** | **+0.39** | +0.25 | -0.34 | **+0.82** | **-0.65** | -0.24 | -0.05 | -0.19 | 19/19 |
| flak | **-0.44** | **-0.40** | +0.02 | +0.30 | **-0.45** | **-0.51** | -0.31 | **-0.78** | +0.26 | -0.34 | **-0.79** | **-0.42** | **+0.38** | **-0.42** | **+0.59** | -0.04 | -0.28 | **-0.54** | -0.20 | 9/29 |
| artillery | **+0.41** | -0.10 | +0.28 | **-1.00** | **-1.00** | +0.11 | **+0.38** | **-0.97** | **+0.57** | +0.02 | **-0.79** | -0.19 | +0.26 | -0.21 | -0.15 | **-0.53** | -0.33 | **-0.60** | -0.17 | 13/25 |
| capstone | **+0.37** | **+0.35** | +0.20 | **-1.00** | **-1.00** | **+0.43** | +0.29 | **-0.98** | +0.35 | +0.02 | **-0.81** | -0.10 | +0.00 | **-0.52** | -0.01 | **-0.36** | -0.24 | **-0.60** | -0.25 | 15/23 |
| `fire_ai_mix` | **+0.57** | **+0.54** | **+0.40** | **+0.36** | **-0.65** | **+0.54** | **+0.46** | -0.18 | **+0.51** | -0.07 | **-0.89** | **+0.49** | +0.26 | -0.26 | **+0.79** | -0.34 | **+0.34** | -0.15 | -0.26 | 24/14 |

Flat 750 (the composition row is mismatched there and is not shown):

| Fire \ enemy | Windrunner | Talon | Stormcaller | Roc | Thunderhead | Reef Runner | Pummeler | Shellback | Spoutling | Brinecaster | Leviathan | Sentinel | Bruiser | Lancer | Guardian | Siege Beast | Skai mix | Water mix |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| core | **+0.45** | +0.33 | **+0.50** | +0.27 | **-0.62** | **+0.38** | **-0.49** | **-0.95** | **+0.59** | +0.18 | **-0.78** | +0.18 | -0.12 | +0.33 | **+0.44** | -0.30 | +0.26 | **-0.61** |
| brawler | **+0.45** | **+0.39** | +0.15 | **-1.00** | **-1.00** | **+0.38** | +0.13 | **+0.62** | **+0.37** | **-0.44** | **-0.95** | +0.10 | -0.15 | **-0.53** | **+0.82** | **-0.57** | -0.24 | +0.06 |
| flak | **-0.45** | **-0.46** | +0.22 | **+0.41** | **-0.43** | **-0.47** | **-0.38** | **-0.69** | +0.27 | -0.16 | **-0.70** | **-0.49** | +0.26 | **-0.43** | **+0.57** | -0.15 | -0.09 | **-0.44** |
| artillery | -0.06 | -0.29 | +0.24 | **-1.00** | **-1.00** | -0.16 | +0.12 | **-0.83** | +0.33 | -0.14 | **-0.70** | -0.30 | +0.01 | -0.29 | -0.19 | **-0.55** | **-0.45** | **-0.65** |
| capstone | +0.22 | +0.17 | +0.25 | **-1.00** | **-1.00** | +0.26 | -0.03 | **-1.00** | +0.26 | -0.01 | **-0.72** | -0.15 | -0.25 | **-0.51** | -0.02 | -0.28 | -0.26 | **-0.64** |

**Composition (the binding fight gate).** `fire_ai_mix` (1575) at 1500 against two sets of `skai_ai_mix` (1630): **+0.34** (seats +0.37, +0.32); against two sets of `water_ai_mix` (1580): **-0.15** (seats +0.09, -0.40); against one `earth_ai_mix` (1600): **-0.26** (seats -0.27, -0.25). All three inside ±0.35, Skai at the edge. The existing mixes are 0.68 apart (Skai against Water), so a Fire mix inside ±0.35 of all three must sit near the middle. Only brawler-heavy mixes with two or three anti-air frames got there: a range-2 brawler is absorbed by Shellback domes (mixes -0.6 or worse against Water), and every mix with more ranged frames ran above +0.40 against Skai (round notes in the report).

**Rule 4** (every Fire combat frame wins and loses at least one cross-faction pair at 1500, mean of seats): holds for all five. Tool check lines on this data: `rule4_no_dominant_unit` and `rule4_every_unit_wins` PASS; `rule1_no_immunity` fails only because the scratch set has no Fire static defence (3.2 adds one); `rule2` (drench), `rule3` (Leviathan), `rule5` (terrain answers), `rule6` (Stormcaller against the Great Aerie) and `matchups_agree` fail as they do on `main` without Fire.

### 4.3 HQ floor (rule 6: a Rooted HQ lives at least 15 s against 30 supply)

| Fire attacker | vs Titan | vs Fire HQ | vs Great Aerie | vs Grand Shell |
| --- | --- | --- | --- | --- |
| 15 core | 32.7 | 25.6 | 23.4 | 28.9 |
| 15 brawler | 26.9 | 21.6 | 19.8 | 24.8 |
| 15 flak | 22.4 | 18.1 | 17.4 | 21.2 |
| 10 artillery | 27.3 | 22.6 | 21.4 | 27.1 |
| 7 capstone | 30.5 | 24.4 | 22.8 | 28.3 |
| `fire_ai_mix` x13 units | 30.9 | 24.9 | 22.5 | 28.6 |

No Fire attacker fails (lowest 17.4 s, flak against the Great Aerie; at `structure_damage_multiplier` 0.5 the flak killed it in 14.4 s, hence 0.4). The Rooted Fire HQ fails against Stormcaller x10 (12.5 s), Thunderhead x7 (10.0 s), Brinecaster x15 (6.6 s) and Leviathan x7 (3.0 s); each of those also fails against the Great Aerie (10.9, 8.4, 6.5, 3.0 s), so the cause is the attacker, as the Earth spec found for the Titan.

### 4.4 What could not be brought in range, and why

- **Brawler against light ground and the Shellback (+0.44 to +0.54 at 1500):** the splash on clustered small units is what holds the Water matchup. Cutting the splash to 0.5 moved the composition against Water from -0.15 to -0.40 to -0.53 while moving the Skai margin by under 0.05 (v4, v8). The same pattern as Earth's Bruiser against the Shellback (+0.57), left as is.
- **Flak against light ground (-0.40 to -0.51):** a blast weapon is weak against light armour by the damage table (0.75). Kinetic flak killed light Skai ground too well and put every mix above +0.40 against Skai (v5). It is a specialist, like Earth's Lancer.
- **Core against Pummeler, Shellback, Siege Beast; artillery and capstone against the Shellback:** the existing ranged-against-dome pattern; the Sentinel and Talon read the same.
- **Composition against Skai at +0.34:** at the edge. Scorching adds little against Skai (4.5), and Earth's +0.31 fight margin ended 0 of 72 in AI games, so headroom against Skai in fights is not the risk; FB-9 checks the real one.
- **Layer pairs** (-1.00: brawler, artillery and capstone against flyers) and the **Thunderhead and Leviathan** outliers are left as the Earth spec left them. Unit-against-mix pairs are information; the gate is `fire_ai_mix`.

### 4.5 Estimate of Scorching (unbuilt; **not measured**)

A crude proxy (`reports/fire_spec/README.md`, round v9s): the three scorching frames dealt 1 more health point per second of their cooldown to their primary target (brawler 11.2, artillery 35, capstone 32), the default burn of 1 per second on the struck tile. It ignores burn on splash victims, burn after the target leaves the tile, the 0.8 slow and boiling. Result at 1500: `fire_ai_mix` against Skai +0.34 to +0.34 (unchanged; the cause was not isolated, possibly that the mix's Roc never stands in burn and its light ground units die to splash before the extra damage counts), against Water -0.15 to -0.05, against Earth -0.26 to -0.13. **Reading:** Scorching should push Fire up against the ground factions and leave Skai about where it is; the slow, which the proxy leaves out, likely adds more against melee (Pummeler, Bruiser) than against ranged units that stand still. F-M measures the real thing (`--fights` runs the real `Simulation`, so Scorching is in every fight once F2 is merged). Levers, in order, if a bar fails: `scorch_burn_damage`, then `scorch_enemy_speed_multiplier`, then `scorch_duration_seconds`, then brawler health.

---

## 5. Core changes (faction-neutral)

One core change. Everything else Fire needs already exists: the speed-modifier chain (Momentum, Tailoring), the damage-modifier chain (Momentum; Burnout's damage burst), the faction command, codec and script-parser registration (`cast_wave`, `raise_ground`, `recast_unit`; Burnout's command), the water mutators (`TerrainGrid.SetWater`, `SetWaterDepth`, internal to `Rts.Sim`), the floored non-combat damage pattern (quake), `air_damage_multiplier` (Earth C3), the faction-tuning loader pattern (`EarthTuning`).

| ID | Change | Where | Pins |
| --- | --- | --- | --- |
| **FC-1** | **`IShotFiredHook`**, the attacker-side, fire-time twin of C2's `IIncomingHitHook`: `string Id`; `void OnShotFired(Simulation sim, Unit attacker, Unit target, WeaponDefinition weapon)`. Registered with `Simulation.RegisterShotFiredHook` (only in `OnMatchStart`, list sorted by `Id` ordinal, empty or duplicate Id throws: a copy of `RegisterIncomingHitHook`); read-only `Simulation.ShotFiredHooks`. Called in `CombatSystem.Fire` once per shot, in ascending `Id` order, **after** the dome block (so a shell a dome absorbs in full, which returns early, calls nothing; a partly absorbed shell, a melee hit, a 0-damage shot and a shot at an ownerless target call it once) and **before** the hit lands (delay 0) or is queued. A hook may write only its owner's own hashed buffer; it must not change units, players, terrain or the RNG. `ComputeStateHash` writes, after the incoming-hit hook Ids and before the hand-over policy: **only when at least one shot hook is registered**, the count and each Id. Update the headers of `CombatSystem.cs` (rule list) and `Simulation.cs` (step 6c and the hash-order sentence) and the hash-order paragraph of `specs/README.md`. | `Combat/IShotFiredHook.cs` (new), `Combat/CombatSystem.cs` (`Fire`, about 475 to 489), `Simulation.cs` | none: with no hook registered no code path, event or hash byte changes; only matches with a Fire player register one (F2) |

**Why a hook and not something already there.** At landing (C2) a hit without a blast no longer knows its source weapon (`PendingHit.SourceDefinitionId` is "" without a blast), and the attacker may be dead, so a landing hook cannot tell a scorching shot from another. `IDamageModifier` sees the attacker but must stay read-only. Reading `ShotFiredEvent` back from the event log inside the step would make events an input (architecture rule 8). Detecting "fired this tick" in step 8 from `Unit.CooldownTicksRemaining` would work today but couples Fire to an unwritten invariant of the cooldown code and loses shots whose target died in 6d. The hook is the smallest explicit seam, and any later faction can use it.

**Why the hash write is conditional.** It keeps F0 a zero-pin change that can merge before F1. The order is still fixed: when present, the list is always in the same place. Precedent: E1's queue-entry fields add bytes only when an entry exists.

Outside the core:
- **Loader (F1):** `FireTuning` joins the required tuning files in `DataLoader.BuildTuning` (316 to 337) and `Tuning`; `FireTuning.CheckReferences` after `CheckReferences`, as `EarthTuning` (the existing faction-tuning-in-core debt, noted again).
- **Terrain comment (F1):** the comment of `ground_scorched_speed_multiplier` in `tuning/terrain.json` and `TerrainTuning.cs` says the key is unused because Scorching keeps its tiles in mechanic state (2, Q-8). The text change moves the tuning digest, inside F1's one re-pin.
- **AI (F4):** rule AI-1 (anti-air floor) and two optional faction-plan keys; the generic ability-use path (view field `Abilities`, intent `UseAbility`, plan block `abilities`) and rule BU for Burnout. The brain names no faction or unit; the two plumbing files name `Rts.Sim.Factions.Fire` types, as they already name Water types.
- **Harness (F4):** two mechanic detectors in `MechanicDetectors.All`: `scorching` (`GroundScorchedEvent`, every player of the event's team) and `burnout` (`BurnoutStartedEvent`, the owner); applicable when the faction's `mechanic_id` is `scorching` (the Momentum detector's pattern). Otherwise nothing: `--fights` and `--hq-floor` use the real `Simulation`, so Scorching is measured once built; burn and the Burnout cost report `UnitDamagedEvent` with attacker `None`, which `SummaryObserver` and `GameTrace` already handle for quake damage.

---

## 6. Build packages, in order

Every Sim package: Sonnet builder, then the `sim-reviewer` before merge. Default test set-up: `TestWorld.StartedEconomy()` (20 ticks/s), shipped tuning, test-local catalogs. "Fold" means the expected `Fix64` is computed in the test by the same operations in the same order. Each package's report lists every pin old to new with its cause, as `reports/earth_e1/README.md` does.

| Package | What | Blocked by | Pins that move | Determinism review |
| --- | --- | --- | --- | --- |
| F0 | FC-1 shot hook | nothing | none | yes |
| F1 | all Fire data, `fire.json`, mechanic shell, loader checks, inventories | Q-1, Q-2 | every content digest and state hash once (the one re-pin); new `fire_smoke` pin | yes |
| F2 | Scorching behaviour | F1 | `fire_smoke` only | yes |
| F3 | Burnout | Q-3 (no rule exists) | unknown | yes |
| F4 | Fire AI plan, rule AI-1, harness cells | F2 | none | yes (`rts/src/Ai`) |
| F-M | measurement against fixed bars | F4 | none | no |
| F-U | PC-session hand-off notes | F2 | none | no |
| F-A | art | Q-16 | none | no |

### F0: the shot-fired hook (FC-1)

Files: `Combat/IShotFiredHook.cs`, `Combat/CombatSystem.cs`, `Simulation.cs`, `specs/README.md`; tests `Sim.Tests/Combat/ShotFiredHookTests.cs`. Set-up: `CombatRig` with a test hook class (Id "test") that records (tick, attacker ID, target ID, target position, weapon definition ID) per call into a list.
- SF-1 **Nothing moves:** every existing test passes unchanged, including the smoke, economy_smoke and earth_smoke pins and every trace pin (no hook is registered in any shipped match).
- SF-2 A ranged shot with `hit_delay_ticks` 2 is recorded once, on its fire tick, with the target's position on that tick (the target walks away during the delay; the recorded position does not change); a melee hit once; two attackers firing on one tick are recorded in ascending attacker ID.
- SF-3 Domes: a shell a dome absorbs in full is not recorded; a shell it absorbs in part is recorded once.
- SF-4 Registration outside `OnMatchStart` throws; an empty or duplicate Id throws; two hooks ("a", "b") are called a then b for every shot.
- SF-5 Hash: with one hook registered the state hash differs from the same match with none; renaming the hook changes it; the hook adds no entity, event or RNG draw (event list and RNG state equal with and without it).

### F1: Fire data, `fire.json`, mechanic shell (the one re-pin; blocked by Q-1 and Q-2)

Scope: the unit, research and faction files of section 3 under the IDs and names of the answered Q-2, each with comment lines (`Source: fire_faction.md <section>; placeholder`); every `fire.json` key of 2.7; `FireTuning` and its loader checks; the terrain comment of section 5; `"scorching"` in the faction comment ranges; `ScorchingMechanic` registered in `BuiltInMechanics` (`Id` "scorching", empty `OnTick`, registers nothing, `WriteHash` writing the two counts, 0 and 0); `rts/data/scripts/fire_smoke.json` (player 1 `fire`, trains the core and brawler frames and attacks so that brawler shots land; 2400 ticks; a seed the builder confirms is in no file on any `origin` branch, and never 20261128, 20261219 or 20261223). The fight settings already pin explicit unit lists (`fights.json`, `heldout.json`, `heldout2.json`, `roster_numbers_1.json` pin the 11 Skai and Water units, `earth_faction.json` the 16), so Fire units enter no existing sweep; check, do not assume.

Tests (`Sim.Tests/Fire/FireDataTests.cs`):
- F1-1 Data loads; `fire` has `mechanic_id` "scorching", the HQ of 3.1, 14 units (worker, five combat, HQ, seven buildings) unless Q-2 changes the count; research totals 50 c, 300 r, 75 s, equal to the other three trees.
- F1-2 Each `FireTuning` check rejects a bad value naming file and key: a building in `scorch_units`; an unknown ID; an ID of a non-`scorching` faction; `scorch_boil_deep_remaining_depth` 0.5 (equal to the deep threshold) and 0.3 (0.3 x 256 is not whole); each range bound plus and minus one step.
- F1-3 A match with a Fire player creates the mechanic and its hash writes two zero counts; a Skai-versus-Water match does not create it.
- F1-4 The Fire static defence, complete, shoots an airborne Roc 6 tiles away; the flak frame's shot at an airborne Roc removes `12 x 1.0 x 1.1` = 13.2 (blast on armoured, fold) and at a grounded Roc 12.
- F1-5 Skai, Water and Earth play unchanged except hashes: the `aggressive_s5` and `aggressive_s3` traces end on the same tick with the same winner; `--fights` with each pinned settings file (the five above) gives records identical to `main` ignoring `seed` and `state_hash`, and `hq_floor.jsonl` identical except added lines naming the Fire HQ or Fire attackers; `earth_smoke` ends on the same tick with the same outcome.
- F1-6 `fire_smoke.json` runs twice to one pinned hash.
- Inventory edits (extend, never loosen; the E1 report's table is the checklist): `DataLoaderTests` faction count 5 and unit count, health and speed bands (the capstone frame, 330 health and 1.8 tiles/s, is asserted exactly and skipped if outside the plain-unit band, as the Leviathan and Siege Beast are); `WallTests.W15`, `GateTests.G15`; `PrerequisiteTests.T10`; `ResearchTests.R15` (four equal trees); `SplashTests.A12` (brawler, artillery and capstone have blasts); `StructureMultiplierTests.B6`; the C3 test that only the Lancer sets `air_damage_multiplier` (the flak frame sets 1.1); `FightTests.Sweep_IsDeterministic` (Fire floor trials); `GroundingAbilityTests.D9` unchanged (Fire has no grounding).
- Re-pins as E1 did (smoke, economy_smoke, earth_smoke, the `aggressive_s5` and `aggressive_s3` traces, `V2ReferenceHash`, the blind trace, `S3SelfTraceHash`, the ablation hashes, `GoldenFinalHash`, `NoSplashFightTests`, `tutorial_01`), each with old value, new value and cause; `HANDOFF_UNITY.md` and `STATUS.md` updated.

### F2: Scorching (blocked by F1)

Scope: all of section 2: the shot hook and speed modifier registered in `OnMatchStart`, the buffer, 8.1 to 8.4, hash, events, queries. Set-up unless stated: flat 32 x 32 test map, player 1 Fire (team 1) with a brawler frame, player 2 Skai or Water (team 2), shipped `fire.json`. Tests `Sim.Tests/Fire/ScorchingTests.cs`:
- S-1 Conversions: duration 160 ticks and burn interval 20 ticks at 20 tps; 240 and 30 at 30 tps.
- S-2 A brawler hit on an enemy standing at (10.5, 10.5) on tick T: after step 8 of T, tile (10, 10) is scorched, team 1, expiry T + 160; one `ground_scorched` with that tile. A core-frame shot scorches nothing. A Skai unit given a test weapon equal to the brawler's scorches nothing (not a Fire unit).
- S-3 With `scorch_radius_tiles` 1 (test edit): the 9 tiles in ascending index; a wall, a footprint, a gate and a resource-field tile inside the square are skipped and not reported.
- S-4 An artillery shell fully absorbed by a Shellback dome scorches nothing; a partly absorbed one scorches the target's tile.
- S-5 A test scorching weapon that can hit air: a shot at an airborne flyer scorches nothing; at a grounded flyer it scorches the flyer's tile.
- S-6 Fade: present at the end of T + 159, gone at T + 160 with one `scorch_faded`; a second hit on the tile at T + 100 moves the fade to T + 260.
- S-7 Overwrite (Fire mirror, two teams, both brawlers hitting units on one tile on one tick): the tile belongs to the team of the attacker with the higher ID; swap the IDs and the other team wins.
- S-8 Slow: an enemy ground unit on a team-1 tile moves `0.8 x` its speed (fold through `MovementSystem.StepLength`); own unit full speed; an airborne enemy flyer full speed; a grounded enemy flyer `0.8 x`; an enemy water unit on a scorched shallow tile `0.8 x` its water multiplier (boiling off; test sets `scorch_boils_water` false).
- S-9 Burn: an enemy light unit at 100 health on a team-1 tile loses 1 on each tick with `tick % 20 == 0`, each with `UnitDamagedEvent` attacker `None`, and stops at 1; untouched: a structure, an HQ Rooted and Uprooted, a unit under construction, an invulnerable HQ, an own unit, an airborne flyer; an enemy worker is burned.
- S-10 Burn and Attunement: an Earth unit burned ten times has no Attunement entry (`TryGetAttunement` false).
- S-11 Boil: a shallow tile (0.25 deep, team 2) scorched becomes 0 with team None; a deep tile (0.75) becomes 0.25 with team 2; two requests on one deep tile in one tick leave it dry; with `scorch_boils_water` false nothing changes.
- S-12 Pathing: scorching a dry tile leaves `TerrainGrid.Version` unchanged; boiling a shallow tile dry advances it once. The report states flow-field rebuilds in a 60 s `fire_smoke` run with Scorching on and with `scorch_units` emptied (information, the G-6 method).
- S-13 Two runs equal at every hash tick; a brawler hit one tick later changes the next hash.
- S-14 Hash coverage: flipping the scorched count, one tile's index, team or expiry changes the state hash and restores it when undone (the A-10 method, internal test access to the tile set).
- S-15 Skai, Water and Earth pins unchanged (smoke, economy_smoke, earth_smoke, traces); `fire_smoke` re-pinned with the cause (hook and speed modifier registered; mechanic hash filled).

### F3: Burnout (blocked by Q-3)

Not specified: the design doc's rule is not in the repository. When it arrives, this spec gets a revision with a section 2b, its keys in `fire.json` (which moves the digest again, a second re-pin that F1 cannot avoid; Q-3 says so), its tests, and its AI use (lesson 2): either the package adds the AI rule that issues it, or its first line says the AI does not use it.

### F4: Fire AI plan, rule AI-1, harness cells (blocked by F2; no Sim change)

**Plan** (`fire` block, identical in `aggressive_s5.json` and the six candidate profiles `aggressive_s5_e`, `_kite`, `_mid`, `_s`, `_fp2`, `_rr`; every value a placeholder with its comment line):
- `worker_unit` worker frame; `scout_unit` core frame; `supply_building` supply frame; `drop_off_building` drop-off frame.
- `build_order`: production 1 at 0, supply 1 at 6, production 2 at 12, supply 2 at 16 (Earth's).
- `composition`: brawler 60, flak 25, core 15, artillery 0, capstone 0 (the measured `fire_ai_mix` ratio 8 : 3 : 2). Lesson 1: after 8 enemy supply is seen this is 30 percent of the mix; it sets the opening army and the base the counter-mix adds to.
- `min_anti_air_share` 0.35 and `anti_air_trigger_supply` 1 (AI-1 below): the mix always holds at least 35 percent anti-air weight once any enemy flyer is in the AI's enemy model (`fire_ai_mix` holds 38 percent).
- `attack_tide_min` 0, `attack_tide_max` 1, `attack_tide_override_supply` 20; `support_units` {}; `support_needs` {}; `cycle_preference` as the Earth plan.
- `openings` (variety; the developer wants a variety of tactics):
  - `fire_standard`, weight 40: the plan's build order and composition; `handover_seconds` 300, `expand_at_seconds` 240, `early_expansion_seconds` 0, `attack_army_supply` 8, `attack_min_supply` 14 (copied from `water_standard`).
  - `fire_pressure`, weight 30: production 1 at 0, supply 1 at 5, production 2 at 8, supply 2 at 16; composition brawler 70, core 30; handover 300, expand 300, early 0, attack 6 and 8 (timings of `water_grasper_pressure`).
  - `fire_artillery_tech`, weight 30: production 1 at 0, supply 1 at 6, tech 1 at 12, supply 2 at 16; composition brawler 40, flak 25, artillery 20, core 15; handover 480, expand 240, early 0, attack 12 and 16 (timings of `water_leviathan_tech`; the artillery research is bought by rule RQ-1, `use_research` true in `aggressive_s5`).
- No support units, no casts: Fire has no active ability (lesson 2); Scorching works through ordinary attacks.

**Rule AI-1, anti-air floor** (new file `rts/src/Ai/AiAirFloor.cs`; called in `AiBrain` where `_composition` is set, about line 1276, on the mix or plan composition before `BudgetComposition`). Faction-plan keys, optional, absent means off, so every existing plan and trace is unchanged:
- `min_anti_air_share`: fraction 0 to 0.9 (absent 0).
- `anti_air_trigger_supply`: supply 0 to 200 (absent 1); 0 means the floor applies even before any flyer is seen.

Algorithm, integers and `Fix64`, IDs in ordinal order. Input mix M (unit ID to weight), plan composition P, share s, trigger g. An ID is anti-air when its definition's weapon lists air in `can_target`. Let `E` = the enemy model's air army supply (sum over model entries whose definition layer is Air of count x supply, the same counts `AiCounter.Mix` reads), `T` = sum of M, `A` = sum of M over anti-air IDs.
1. If s is 0, or E < g, or T is 0, or `FromInt(A) >= s x FromInt(T)`: return M unchanged.
2. `D = CeilToInt((s x FromInt(T) - FromInt(A)) / (One - s))`, the weight to add so that `(A + D) / (T + D) >= s`.
3. Basis: b_i = P[i] for anti-air IDs with P[i] above 0; if there are none, b_i = 1 for every anti-air unit of the faction's pool (`AiCounter.Pool`). B = sum of b.
4. Each such ID gets `floor(D x b_i / B)` added (integer arithmetic); the remainder goes to the ID with the largest b_i, ties to the lowest ordinal ID.
- Worked example (test AI-3): M = {brawler 1000, core 0, flak 0}, P = {brawler 60, flak 25, core 15}, s 0.35, one Roc in the model. T 1000, A 0, D = ceil(350 / 0.65) = ceil(538.46...) = 539; flak `floor(539 x 25 / 40)` = 336, core `floor(539 x 15 / 40)` = 202, remainder 1 to flak; result {brawler 1000, core 202, flak 337}, share 539 / 1539 = 0.3502.

**Harness:** `tuning/harness_batch.json` `matchups` gains `earth_vs_fire`, `fire_vs_fire`, `fire_vs_skai`, `fire_vs_water` (ordinal order inside each pair; the file is outside the digest, as E4 showed).

Tests (`Sim.Tests/Ai/AiFirePlanTests.cs`, `AiAirFloorTests.cs`):
- AI-1 The `aggressive_s5` Skai-versus-Water trace and every Earth trace keep hash and end tick (no plan except Fire sets the new keys).
- AI-2 `fire_vs_skai`, `fire_vs_water` and `earth_vs_fire` on `prototype_1v1` end decided within the time limit with fewer than 1 rejected command per 10 issued.
- AI-3 The worked example above, exactly; and the same with `use_counter_mix` off (the floor reads the plan composition).
- AI-4 Unchanged when: the keys are absent; s is 0; no enemy flyer is in the model and g is 1; the share is already met (M = {brawler 600, flak 250, core 150}, A 400 of 1000).
- AI-5 Basis fallback: a plan with no anti-air weight above 0 spreads D equally over the pool's anti-air units, remainder to the lowest ordinal ID.
- AI-6 Loader: `min_anti_air_share` 0.91 and -0.01 rejected naming the key; the `fire` block is present and equal in all seven profiles.
- AI-7 Openings: the three Fire openings load; over 48 seeds each is drawn at least once (`AiOpeningTests` expectations extended).
- Inventory edits (lesson 5): `SkirmishAiTests` profile faction count (4 for the seven profiles with Earth and Fire); `AiOpeningTests` expected opening strings; the batch report and median-cap tests that enumerate matchups.

### F-M: measurement (no code; report `rts/docs/reports/fire_first/`)

Settings `rts/data/scripts/fights/fire_faction.json` (outside the digest; **the builder creates it**, which E-M found missing for Earth): a copy of `earth_faction.json` with the five Fire combat units added to `units`, `fire_ai_mix` (8 brawler, 3 flak, 2 core) added to `compositions`, and flat 750, 1200 (held out) and 1500. Run after F4, so Scorching is on. Bars, **fixed now, before any run**:

| ID | Pass when | Measured without Scorching (4.2) |
| --- | --- | --- |
| FB-1 | `fire_ai_mix` at 1500 against two sets of `skai_ai_mix`, two sets of `water_ai_mix` and one `earth_ai_mix`: each mean -0.35 to +0.35 | +0.34, -0.15, -0.26 |
| FB-2 | brawler against Shellback at 1500: Fire wins both seats | +0.54 |
| FB-3 | flak against Roc at 1500: mean +0.10 to +0.40 and Fire wins at least one seat | +0.30 |
| FB-4 | rule 4 holds for all five Fire combat units at 1500 | holds |
| FB-5 | no Fire attacker kills a Rooted HQ in under 15 s; the Rooted Fire HQ fails only against attackers that also fail against the Great Aerie | holds (lowest 17.4 s) |
| FB-6 | Scorching is felt: the mean of the three FB-1 margins with shipped `fire.json` minus the same with `scorch_units` emptied (a scratch copy, not shipped) is at least +0.02 | not measurable before F2 |
| FB-7 | **anti-air in the AI mix:** in `fire_vs_skai` (72 games), the share of Fire combat units trained that can target air, summed over all games, is at least 0.35, and at least 0.25 in at least 60 of the 72 games | not measurable before F4 |
| FB-8 | **worker-line defence:** in `fire_vs_skai`, the median of Fire's `worker_losses` is at most 16 and the median of `worker_losses_pre_overrun` at most 4 (Earth E-M: median 32.5 workers lost, 6 before the overrun) | not measurable before F4 |
| FB-9 | **not one-sided:** Fire wins between 12 and 60 of 72 games in `fire_vs_skai` and in `fire_vs_water` (Earth: 0 of 72 and 66 of 72) | not measurable before F4 |
| FB-10 | **variety:** in each of `fire_vs_skai` and `fire_vs_water`, each of the three Fire openings is drawn in at least 10 of 72 games, and at least 0.9 of the games have distinct play signatures | not measurable before F4 |

FB-7 to FB-10 are gates, unlike Earth's AI cells (Q-15): fight margins cannot pass them. AI games: `--balance --profile aggressive_s5 --maps prototype_1v1 --matchups fire_vs_skai,fire_vs_water --games 72`, then `earth_vs_fire --games 72` and `fire_vs_fire --games 24` (information only, no bar), a base seed the builder confirms appears in no file on any `origin` branch (the E-M check: `git grep -q -w <seed> <branch>` over every branch of `git branch -r`, with a positive control), never 20261128, 20261219, 20261223 or a spent seed. Information items, stated now: the trained mix by unit; the share of AI-1 floor activations per game (add a counter to the game summary only if it is free; otherwise infer from the trained mix); army supply at 180, 300 and 450 s; predictor accuracy on Fire pairs (`FightSim` and `FightPredictor` do not model Scorching, so they underrate the scorching frames); flow-field rebuilds per minute in `fire_vs_water`.

One revision round is allowed: numbers only, the levers of 4.5 in order (and for FB-7 to FB-9: `min_anti_air_share`, then the plan composition, then the static defence's numbers), a new held-out army value; then the developer decides. Nothing is tuned between the first run and the report.

### F-U: hand-off to the PC session (after F2)

1. Fire in the skirmish faction list; cubes until models exist.
2. Scorched tiles: an ember overlay per tile from `TryGetScorch` or `ground_scorched` and `scorch_faded`, tinted by the owning team, only where the local team sees the tile or has explored it (fog rules as floods).
3. Burn: small damage numbers from `UnitDamagedEvent` with attacker `None` on a scorched tile; boiled water from `TerrainChangedEvent` (steam effect optional).
4. Unit panel: for units in `scorch_units`, show `scorch_display_name` and `scorch_description` from `fire.json`; for the flak, "12, 13.2 against flyers" from `WeaponDefinition.AirDamageMultiplier` (never from a constant).
5. Repeat the Unity-versus-headless hash check after F1 (every pin) and the `fire_smoke` check after F2.

### F-A: art (nothing generated)

Standing decision: no art generation in this work. Fire is "not yet drawn" (FD6); its concept art is scheduled for early access and needs a brief from the developer and the roster (Q-2, Q-16). Until then Unity shows cubes.

---

## Out of scope

Burnout (Q-3); any unit, building or ability the design doc does not name; a Fire damage type (Q-17); writing `SurfaceState.Scorched` to the terrain (2); scorch from abilities or trails (Q-4); the AI avoiding enemy scorch or placing it on purpose (the AI treats burn as environment damage, like a quake: `SkirmishAiController` skips hits with attacker `None`, so burn starts no defence or retreat); `FightSim` and `FightPredictor` modelling Scorching; maps other than `prototype_1v1` for AI evaluation (standing decision); a water flyer (standing decision); art.

---

## 7. Questions for the developer (defaults in force until you reply)

"Blocks" names the packages that cannot start until the question is answered. Every other question has a default the builder uses without waiting.

| # | Question | Default | Blocks |
| --- | --- | --- | --- |
| Q-1 | The design doc's Fire section is not in the repository (1.1: two mechanic names and one rule). Paste it into `rts/docs` (Scorching, Burnout, roster, HQ, buildings, faction name)? | Build F0 now; F2 runs on section 2's proposal; this spec gets a revision when the text arrives. | F1 (with Q-2) |
| Q-2 | The roster: which units does the doc name (names, roles, count)? If it names none, approve a roster through a separate proposal (the frames of section 3 are its measured starting point). | **None: no unit is invented.** F1 waits. The cheapest route is a short proposal that names one unit per frame; the frames' numbers carry over. | F1, and through it F2, F4, F-M, F-U |
| Q-3 | Burnout: what is it? Is it active (a command) or passive? Per unit, per player or per tile? What resets it if a unit is replaced (lesson 4)? Readings the name allows, for orientation only, not proposals: units that grow stronger the longer they fight and then cool down weaker; a sacrifice that ends a unit's life for a burst; a resource that heat spends. | **Not built.** Fire ships with Scorching only. When it is built, its keys move the digest again (a second re-pin that F1 cannot absorb, because the keys are unknown). | F3 |
| Q-4 | How does ground get scorched: by hits of listed units (2.2), by an ability, or by units leaving burning trails? | Hits of `scorch_units` (brawler, artillery, capstone frames). Passive, so the AI and `--fights` use it with no AI code (lesson 2). | none |
| Q-5 | Can burn kill? | No: it stops at 1 health point (quake pattern, no core change, no kill credit). Yes would need a core rule for non-combat kills and their credit. | none |
| Q-6 | Burn and slow numbers and targets: who burns (structures, HQs, workers, flyers), how much, how long, how wide? | Enemy mobile ground and water units including workers; never structures, HQs or airborne flyers; 1 health point per second, speed x0.8, 8 s, the struck tile only. | none |
| Q-7 | Boiling: once per scorch, or for as long as the tile stays scorched? How deep is "deep to shallow"? Does a scorched tile refuse new water? | Once per scorch that touches the tile; deep water left at 0.25 depth; scorched tiles still take water (ADR-006). | none |
| Q-8 | Scorch is kept in mechanic state, not in `TerrainTile.Surface` (2: a surface change rebuilds every flow field). Amend ADR-006 to say so? | Yes: the coordinator adds a one-line amendment when F2 merges; `SurfaceState.Scorched` and `ground_scorched_speed_multiplier` stay, unused. | none |
| Q-9 | Two teams scorch one tile on one tick (mirror or team games): who owns it? | The later shot in the tick, i.e. the attacker with the higher ID. Across ticks, the latest scorch. | none |
| Q-10 | Fire's identity: is "hits hard, up close, wears the ground down" right? The doc gives only "damages and slows" and a look. | As measured (1.2, 3): a melee splash backbone with ranged anti-air, faster than Earth, slower than Skai. | none |
| Q-11 | Rule AI-1 (anti-air floor) is general. Turn it on for Earth too? Earth lost 72 of 72 to Skai with an air signature. | Fire plan only (0.35). Earth unchanged until you say; turning it on for Earth moves no pin and needs its own measurement. | none |
| Q-12 | Fire HQ: 1600 health at 1.2 tiles/s (between the Great Aerie and the Grand Shell), hits air? | As measured (3.1, 4.3). | none |
| Q-13 | Supply: from the supply building and the production building (8 each, as Earth), or producers only? | Both give 8. | none |
| Q-14 | Which units does research gate? | Artillery (25 c, 125 r, 30 s) and capstone (25 c, 175 r, 45 s, plus the tech building standing). | none |
| Q-15 | Make the AI-game bars FB-7 to FB-10 gates (Earth's AI cells were information only)? | Gates, one revision round, then you decide. | none |
| Q-16 | Art: Fire is not drawn. When and with what brief? | Nothing generated (standing decision); cubes in Unity. | F-A |
| Q-17 | A Fire damage type (for example "heat") in the damage table? | No: kinetic and blast only. A new type changes every counter table and Earth's Attunement. | none |

---

Not done here: any run with Scorching (unbuilt; 4.5 is a proxy); Burnout (no rule); kiting (no variant in `--fights`); Fire mirror fights; terrain cases; army values other than 750 and 1500; the static defence and buildings in fights (mobile units only); any AI game (no Fire plan exists yet); a check that the Fire HQ's 1600 health holds in AI games. The frames were measured with `mechanic_id` "none", so a number in section 3 can still move once Scorching is on; F-M decides.
