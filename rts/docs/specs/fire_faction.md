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

---

## 3. Roster: measured role frames, not units (Q-2 blocks the unit files)

The design doc's Fire roster is not in the repository, and a unit the design doc does not name needs its own proposal (standing decision). So this section does not create units. It gives **role frames**: stat lines measured in section 4 that cover the roles every existing faction has (worker, core ranged, a dome-walking melee holder, anti-air, long-range splash, a capstone, HQ, and the standard buildings). When the developer pastes the roster (Q-1) or approves a roster proposal (Q-2), each named unit takes the frame of its role and its ID, display name and `$doc`; F1 then writes the files exactly as Earth's E1 did. A role the doc has and the frames lack, or a frame the doc has no unit for, goes back to the developer before F1.

Frame IDs below are the scratch IDs of `reports/fire_spec/frames.json`; the shipped IDs come from Q-2. Field meanings, units and comment lines as in the existing unit files (`earth/lancer.json` pattern). Every number is a placeholder.

### 3.1 Mobile frames (kind unit, layer ground)

| Frame (role) | health | speed t/s | supply | radius t | cost c/r | build s | armour | sight t | weapon: damage, type, range t, cooldown s, hit delay ticks, targets; extras | scorches |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `f_worker` (worker) | 50 | 2.2 | 1 | 0.35 | 50/0 | 12 | light | 8 | 3, kinetic, 0.3, 1.0, 0, G W; `can_gather` | no |
| `f_core` (core ranged, hits air) | 100 | 2.6 | 2 | 0.45 | 100/0 | 20 | light | 9 | 9, kinetic, 5, 1.0, 2, G W A | no |
| `f_brawler` (melee splash, walks through domes) | 135 | 2.6 | 2 | 0.5 | 125/0 | 22 | armoured | 8 | 10, blast, 1 (melee), 1.2, 0, G W; `splash_radius_tiles` 0.75, `structure_damage_multiplier` 0.5 | yes |
| `f_flak` (anti-air, anti-armour) | 95 | 2.4 | 2 | 0.4 | 100/25 | 22 | light | 10 | 12, blast, 7, 1.0, 2, G W A; `air_damage_multiplier` 1.1 (13.2 against flyers), `structure_damage_multiplier` 0.4 | no |
| `f_artillery` (long-range splash) | 95 | 2.0 | 3 | 0.5 | 150/40 | 30 | light | 10 | 32, blast, 8, 3.0, 2, G W; `splash_radius_tiles` 1.0, `structure_damage_multiplier` 0.5; `requires` artillery research | yes |
| `f_capstone` (heavy splash walker) | 330 | 1.8 | 4 | 1.0 | 300/80 | 60 | armoured | 11 | 30, blast, 6, 2.0, 2, G W; `splash_radius_tiles` 1.0, `structure_damage_multiplier` 0.5; `requires` tech building and capstone research | yes |
| `f_hq` (HQ) | 1600 | 1.2 | 0 | 1.3 | 0/0 | 60 | armoured | 12 | 12, kinetic, 5, 1.0, 2, G W A; `hq`: `is_hq`, `rooted_armour_type` structure, `uprooted_armour_type` armoured, `worker_unit` the worker frame | no |

For scale: Great Aerie 1500 health and 1.5 tiles/s, Grand Shell 1800 and 1.0, Titan 2000 and 0.8 (Q-12). Two of the three units in the AI mix (core, flak) and the HQ hit air; the static defence does too (3.2).

### 3.2 Building frames (kind building, layer ground, footprint 1, speed 0, armour structure, radius 0.5)

| Frame (job) | health | cost c/r | build s | sight | supply | keys |
| --- | --- | --- | --- | --- | --- | --- |
| drop-off | 400 | 100/0 | 20 | 8 | 0 | `is_drop_off` |
| supply | 350 | 100/0 | 20 | 8 | 0 | `provides_supply` 8 (Q-13) |
| production | 450 | 150/0 | 25 | 8 | 0 | `provides_supply` 8, `trains` the five combat frames |
| tech | 400 | 150/50 | 30 | 8 | 0 | `researches` the two research items of 3.3 |
| static defence (hits air) | 300 | 100/0 | 20 | 9 | 1 | `is_static_defence`; weapon 7, kinetic, 7, 1.0, 2, G W A (the Perch Tower's numbers; not measurable in `--fights`) |
| wall | 200 | 25/0 | 5 | 3 | 0 | `is_wall` |
| gate | 200 | 50/0 | 10 | 3 | 0 | `is_wall`, `is_gate` |

Faction file `rts/data/factions/fire.json`: `id` fire, `display_name` "Fire" (FD1 calls it the fire faction; final name per Q-1), `mechanic_id` "scorching", `hq_unit` the HQ, `units` in the order of 3.1 then 3.2. Add `"scorching"` to the `mechanic_id` comment range of all four existing faction files.

### 3.3 Research (`rts/data/research/fire/`)

| Item | At | Gates | cost c/r | seconds |
| --- | --- | --- | --- | --- |
| artillery research | tech building | artillery frame | 25/125 | 30 |
| capstone research | tech building | capstone frame (also needs the tech building standing) | 25/175 | 45 |

Total 50 c, 300 r, 75 s: equal to the Skai, Water and Earth trees (P-007 decision: the same size for every faction; Q-14 for which units are gated).

### 3.4 Roles (from the measured tables at 1500; the source of `matchups.json` entries in F-M)

| Frame | Role | Wins (measured) | Loses (measured) |
| --- | --- | --- | --- |
| core | core ranged, hits air | Stormcaller +0.39, Spoutling +0.52; even with Roc (+0.29), Lancer (+0.21) | Pummeler -0.49, Shellback -0.98, Thunderhead -0.67, Siege Beast -0.48 |
| brawler | melee holder; ignores domes | Windrunner +0.53, Talon +0.50, Reef Runner +0.51, Pummeler +0.46, Shellback +0.54, Guardian +0.82 | air (cannot hit it), Brinecaster -0.62, Siege Beast -0.65, Leviathan -0.99 |
| flak | anti-air, anti-armour | Roc +0.30, Guardian +0.59, Bruiser +0.38 | light ground (Windrunner -0.44, Reef Runner -0.51, Sentinel -0.42), Shellback -0.78 |
| artillery | long-range splash | Windrunner +0.41, Spoutling +0.57, Pummeler +0.38 | air, Shellback -0.97, Siege Beast -0.53 |
| capstone | heavy splash walker | Windrunner +0.37, Reef Runner +0.43 | air, Shellback -0.98, Lancer -0.52 |
| static defence | static anti-air and anti-ground | not measurable in `--fights` (mobile units only) | |

---

## 4. Measured balance (no Scorching, no Burnout)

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

A crude proxy (`reports/fire_spec/README.md`, round v9s): the three scorching frames dealt 1 more health point per second of their cooldown to their primary target (brawler 11.2, artillery 35, capstone 32), the default burn of 1 per second on the struck tile. It ignores burn on splash victims, burn after the target leaves the tile, the 0.8 slow and boiling. Result at 1500: `fire_ai_mix` against Skai +0.34 to +0.34 (unchanged: half of Skai's mix value and both its flyers never stand in burn), against Water -0.15 to -0.05, against Earth -0.26 to -0.13. **Reading:** Scorching should push Fire up against the ground factions and leave Skai about where it is; the slow, which the proxy leaves out, likely adds more against melee (Pummeler, Bruiser) than against ranged units that stand still. F-M measures the real thing (`--fights` runs the real `Simulation`, so Scorching is in every fight once F2 is merged). Levers, in order, if a bar fails: `scorch_burn_damage`, then `scorch_enemy_speed_multiplier`, then `scorch_duration_seconds`, then brawler health.
