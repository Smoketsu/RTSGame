<!-- rts/docs/HANDOFF_UNITY.md -->
# Handoff to the Unity session (developer's PC)

Written 21 Nov 2026 by the cloud session, for the session that owns `rts/src/Game` and drives the Unity editor through Funplay. It says what changed on `main`, what to build next and in what order, and what is still on its way from the cloud side. It is a pointer to the specs, not a copy of them; where this file and a spec disagree, the spec wins.

**Art integration update, 15 Dec 2026.** Start with the [Solstice V18 implementation plan](https://github.com/Smoketsu/RTSGame/blob/review/art-v18/rts/docs/SOLSTICE_UNITY.md) for the current branch, two local releases and editor checks.

## 1. The direction

The developer decided on 21 Nov: **get every feature usable by a player first, then make the AI work.** All AI work is paused. Almost every game feature already exists in the simulation, but Unity lets a player only move, attack, attack-move, stop, gather, and root or uproot the HQ. Closing that gap is your work.

## 2. Before you start

1. `git pull` on `main`. Check `git log -1 origin/main` is at or after the commit that added this file.
2. Read, in this order: `CLAUDE.md` (root), `rts/src/Game/CLAUDE.md`, `rts/docs/STATUS.md`, `rts/docs/specs/player_interface.md` (your build spec), `rts/docs/UNITY_SETUP.md`.
3. Open Unity on `rts/src/Game` before starting the session, so the Funplay tools connect. If they are missing, start a new session; do not edit scenes by hand.
4. Run the hash check in section 4 once, before changing anything. It has not been run since several simulation changes.

## 3. What changed in the simulation that Unity must know

- **Every state hash moved twice on 21 Nov** (research was added, then the rally point joined the hash). Old values in notes or logs no longer match.

- **Scorch evaporation (15 Dec 2026)** changes the content digest. Refresh player data from this revision before comparing hashes. A deep direct hit leaves 56 drops. Striking a flood source boils up to 20 drops off each eligible cardinal neighbour. Use the simulation’s reported drop count for steam.

| Check | New value |
| --- | --- |
| Harness, default script `rts/data/scripts/smoke.json` | `STATE_HASH=460ffdee88863e90` |
| Harness, `--script rts/data/scripts/economy_smoke.json` (the script `SimulationHost` plays by default; builds a tower, so its play is the one the P-009 tower values touch) | `STATE_HASH=340f8127d39856f9` |
| Harness, `--script rts/data/scripts/earth_smoke.json` (Skai against Earth; new in Earth E1, re-pinned in E2, E5, Fire F1, P-010, P-009/P-011, P-012, the flood-rules fix of 15 Dec and the Scorch evaporation adjustment, not played by Unity) | `STATE_HASH=3c4a15d7a698b66f` |
| Harness, `--script rts/data/scripts/fire_smoke.json` (Fire against Water; new in Fire F1, re-pinned in F2, F3, P-010 (burn 1 to 2), P-009/P-011, P-012, the flood-rules fix of 15 Dec and the Scorch evaporation adjustment, not played by Unity) | `STATE_HASH=fb9685d593c8e0de` |

- **P-012 option A (10 Dec 2026): every hash above moved once more, play did not outside Fire against Water.** Old values: smoke `cfd57e23fa35ba91`, economy_smoke `45623cf69a85f8c0`, earth_smoke `60991fa32d2ed032`, fire_smoke `30d3169524cf5609`. Why: the new key `burnout_doused_by_damage_type` (and its comment line) in `tuning/fire.json` changed the content digest, and the Fire mechanic's hash now writes one more count (the douse buffer, always 0 at hash time) and registers an incoming-hit hook. End ticks and outcomes of all 16 scripts under `rts/data/scripts` that were played are identical to before, and one-game traces of skai_vs_earth, earth_vs_water, fire_vs_skai, earth_vs_fire, fire_vs_fire and water_vs_water (games 0 and 1, seed 7701042219) have the same end tick, winner, play signature and trace text. Only Fire against Water can differ: a drench hit on a burning Fire unit now ends its Burnout burst. **The PC session repeats the Unity hash check for every script it plays against the values in this table.**

- **P-009 and P-011 (4 Dec 2026): every hash above moved again.** Old values: smoke `64841a3e4b66a196`, economy_smoke `27e0a3f9f318c6ed`, earth_smoke `c63fae59d1631c21`, fire_smoke `06777f6668e9e46e`. The four tower files (`damage`, `range_tiles`, `max_health`, `build_seconds`, new `structure_damage_multiplier` and `air_damage_multiplier`) and the AI profiles (towers in the build orders, `predictor_kite_factor`, Earth caster and opening weights) changed, and every data byte is in the content digest. smoke, earth_smoke and fire_smoke build no tower: their end ticks and outcomes are identical to before (hash only). economy_smoke builds a tower, so its play may differ in principle; its end tick (undecided 1499) and printed outcome are identical, only the hash lines moved. **The PC session repeats the Unity hash check for every script it plays (smoke, economy_smoke and any other) against the values in this table.** See `rts/docs/reports/p009_p011/README.md`.

- **P-010 (4 Dec 2026): every hash above moved, play did not.** `scorch_burn_damage` went from 1 to 2 in `tuning/fire.json` and its comment line changed; the data bytes are in the content digest, which is in every state hash. Outcomes, end ticks and traces of the non-Fire scripts are identical to before. The PC session must repeat the Unity hash check for all scripts (smoke, economy_smoke and any other script it plays) against the values in this table.

- **Fire F1 (Dec 2026, `rts/docs/specs/fire_faction.md`): smoke, economy_smoke and earth_smoke moved once more.** Why: the Fire data files and `tuning/fire.json` changed the content digest (and the terrain tuning comment text). Skai, Water and Earth play exactly as before (end ticks and winners unchanged; see `rts/docs/reports/fire_f1/README.md`). Old values: smoke `b1ce6a7bd9467f9d`, economy_smoke `fcc1c3c1ff6b32fe`, earth_smoke `1616e3515b950326`.

- **Earth E1 (Dec 2026, `rts/docs/specs/earth_faction.md`): the pins above moved once more.** Why: the Earth data files and `tuning/earth.json` keys changed the content digest, `air_damage_multiplier` joined the weapon digest, and the state hash now writes the incoming-hit hook count. Skai and Water play exactly as before (traces and `--fights` records are unchanged apart from hashes). New for Unity: `Unit.ProductionEntries` (`IReadOnlyList<ProductionEntry>`: `Ticks`, `PaidCommon`, `PaidRare`, `HealthFraction`, `Origin`), one per `ProductionQueue` entry; the queue bar should read `ProductionEntries[0].Ticks` instead of `EconomyRules.QueueEntryTicks(queue[0])` (`CommandCard.cs` around line 550) now that Recasting is merged (E3); `UnitTrainedEvent.Origin` and `ProductionCancelledEvent.Origin` (empty for normal orders); `WeaponDefinition.AirDamageMultiplier` (no Unity script shows weapon damage yet). The Earth faction loads (mechanic `tailoring` was a shell in E1; packages E2 to E5 are now merged on `main`, see the section below) and is not yet in the skirmish faction list.
- **Research exists** (`rts/docs/specs/research_and_unlocks.md`, package R1). The Storm Spire and Reef Workshop each list research items in `Definition.Economy.Researches`. A player queues one with the ordinary train order: `train_unit(building, researchId)`. Stormcaller, Thunderhead, Ink Lobber and Leviathan cannot be trained until their item is done.
  - Queries: `Player.HasResearched(id)`, `EconomyRules.IsResearchQueued(...)`, `EconomyRules.QueueEntryTicks(...)`, `EconomyRules.FirstMissingRequirement(...)` (now also returns research IDs). Names: `Content.Researches[id].DisplayName`.
  - Event: `ResearchCompletedEvent`. Show it for the local player only; an enemy's research is never shown.
  - **A production queue can now hold a research ID.** Any Unity code that looks a queue entry up in `Content.Units` must also accept an ID found in `Content.Researches`, or it will throw.
- **The AI does not research yet.** In a match against the AI it will not build the four gated units. That is expected until the AI work resumes.

### Earth for the PC session (E-U, 3 Dec 2026)

Packages E1 to E5 are merged on main; current hashes smoke `460ffdee88863e90`, economy_smoke `340f8127d39856f9`, earth_smoke `3c4a15d7a698b66f` (all moved by Fire F1, by P-010, by P-009/P-011, by P-012, by the flood-rules fix of 15 Dec and by the Scorch evaporation adjustment); new command kinds `recast_unit` and `raise_ground` (23 kinds, `ProtocolVersion` 3, replay format 2 unchanged).

1. Earth in the skirmish faction list; cubes until models exist.
2. Command card:
   - a Recast group on selected recastable units with a station in range (`into` options with price and length from 2.3; disabled with the rejection reason otherwise);
   - the station's queue bar reads `Unit.ProductionEntries[0].Ticks` instead of `EconomyRules.QueueEntryTicks(queue[0])` (`CommandCard.cs` 550);
   - `unit_recast` plays a dissolve, not a death;
   - no rally-point button on a station.
3. Attunement: one small bar per damage type from `TryGetAttunement`, only for units the local team sees.
4. Raise Ground: point targeting like the wave (`raise_display_name`, `raise_description`, cooldown from `TryGetRaiseReadyTick`); draw Raised tiles on `TerrainChangedEvent`.
5. Gravity Spire: the existing `cast_grounding` input with a structure selected.
6. `RejectionTexts.cs`: `not_recastable` "This unit cannot be recast", `no_station` "Needs a Shaping Structure", `cannot_recast_into` "Cannot recast into that".
7. Repeat the Unity-versus-headless hash check after E1.
8. `air_damage_multiplier` (C3): no Unity script shows weapon damage today (`SelectionController.cs` is the only weapon reader). When a unit tooltip or panel shows damage, show the air value as well when the key is not 1 (Lancer: "21, 15.75 against flyers"), read from `WeaponDefinition.AirDamageMultiplier`; never compute it in Unity from a constant.

The AI does not yet use Raise Ground or Recasting, so those are only reachable by player input.

### Fire for the PC session (F-U, 3 Dec 2026)

Fire F0 to F3 are merged on main (`rts/docs/specs/fire_faction.md`, revision 2). F4 (the Fire AI plan and its use of Burnout) is merged too (3 Dec), so an AI Fire player casts Burnout. Fire has no art or models: nothing was generated (F-A, FD6), and Unity shows cubes until the developer gives a brief.

1. Fire in the skirmish faction list: automatic from data. `Bootstrap/MatchLauncher.cs` lists every faction with an `hq_unit`; Fire (`rts/data/factions/fire.json`, `mechanic_id` `scorching`) has one. Check only. `aggressive_s5` has a Fire plan (F4), so an AI slot can be set to Fire.
2. Roster, for cube placeholders, models and HUD build buttons. Display names are in `rts/data/units/fire/<name>.json`; the buttons come from data, and no Fire ID is in Unity code:
   - Units: `fire.stoker` (Stoker, the worker), `fire.ember_slinger` (Ember Slinger), `fire.slagfist` (Slagfist), `fire.skyburner` (Skyburner), `fire.magma_mortar` (Magma Mortar), `fire.pyroclast` (Pyroclast), `fire.caldera` (Caldera, the HQ).
   - Buildings: `fire.slag_pit` (Slag Pit), `fire.vent_stack` (Vent Stack), `fire.plasma_forge` (Plasma Forge), `fire.magma_crucible` (Magma Crucible), `fire.brazier` (Brazier), `fire.obsidian_wall` (Obsidian Wall), `fire.obsidian_gate` (Obsidian Gate).
   - Research (`rts/data/research/fire/`): `fire.magma_mortar_plans`, `fire.pyroclast_plans`.
3. The Burnout button: command `burnout` (`BurnoutCommand`, kind name "burnout"; fields tick, issuer, sequence, unit). It must go through `Simulation.Submit` like every order, one command per selected unit, no target, in ascending entity ID.
   - Who can cast: the mechanic's public `CanBurnout(sim, unit)`, read from `sim.Mechanics` under `scorching`. The units are the list `burnout_units` in `rts/data/tuning/fire.json`.
   - Cost, length and cooldown are read from `rts/data/tuning/fire.json` when drawn, never typed into Unity: `burnout_health_cost_fraction` (the cost itself is `BurnoutHealthCost(unit)`), `burnout_duration_seconds`, and `burnout_cooldown_seconds` (counted from the cast). Label and tooltip: `burnout_display_name` and `burnout_description`.
   - Cooldown left: `TryGetBurnout(id, out endTick, out readyTick)`; ready tick minus the current tick, in seconds. "Not enough health" when `Health <= BurnoutHealthCost(unit)`.
   - `IsBurning` is internal to the sim. Use `TryGetBurnout` and compare the end tick with the current tick.
4. Drawing Fire state, read-only, from events and queries. Draw only what the local team sees:
   - `burnout_started` (`BurnoutStartedEvent`: Unit, Owner, HealthCost, EndTick, ReadyTick) starts the burning look; `burnout_ended` (`BurnoutEndedEvent`: Unit) ends it. Also cover the case where the end tick passes without an event (unit gone). **P-012 (10 Dec 2026): a hit of the damage type in `burnout_doused_by_damage_type` ("drench") ends a burning unit's burst early.** The sim then emits `burnout_doused` (`BurnoutDousedEvent`: Unit) and, on the same tick, `burnout_ended`; the end tick from `TryGetBurnout` is that tick and the ready tick is unchanged (the cooldown keeps running). The burning look should stop on `burnout_ended` as before; `burnout_doused` is only for an optional steam or hiss cue.
   - Cost and burn damage arrive as `unit_damaged` (`UnitDamagedEvent`) with attacker `None`.
   - Scorched tiles: `ground_scorched` (`GroundScorchedEvent`: Team, Tiles) and `scorch_faded` (`ScorchFadedEvent`: Tiles). Tint by team, with the fog rules of floods. `TryGetScorch(tileIndex, out team, out expiryTick)` reads one tile. The set of scorched tiles has no public enumerator, so either query each tile you draw or keep your own set from the events.
5. `Hud/RejectionTexts.cs`, the `burnout` reasons. Current rows: `unknown_unit` "Unit lost"; `under_construction` "Still under construction"; `on_cooldown` "Not ready" (it also covers a unit still burning).
   - `insufficient_health`: no row, so it is shown raw. Add "Not enough health to burn out".
   - `not_owner` and `no_ability`: null, so they are not shown. The Burnout button should be greyed out instead of relying on these.
6. Boiling: no dedicated event. Boiled tiles arrive as `terrain_changed` (`TerrainChangedEvent`), which covers every terrain write, so Unity cannot tell boiling from flooding. Steam is optional (spec F-U item 6).
7. The comparison script: `rts/data/scripts/fire_smoke.json`, harness hash `30d3169524cf5609` (listed in the table of section 3; left as it is). Unity's `SimulationHost` plays `economy_smoke.json` by default; whether it can load `fire_smoke.json` was not checked. The Unity-against-harness check of section 4 covers the pins that Unity plays.
8. Unit panel: for units in `scorch_units`, show `scorch_display_name` and `scorch_description` from `fire.json`. For the Skyburner, show the air value when it differs from 1, read from `WeaponDefinition.AirDamageMultiplier` (no Unity script shows weapon damage yet).
9. Playtest note: the developer can watch an AI Fire player cast Burnout and scorch now that F4 is on main.

## 4. The hash check (run first, and after every package)

1. Headless: `dotnet run --project rts/tools/BalanceHarness -- --data rts/data --script rts/data/scripts/economy_smoke.json`. Note the `STATE_HASH=` line; after the Scorch evaporation adjustment it is `340f8127d39856f9` (it was `86fb867f29d4bdb9` after P-012, `45623cf69a85f8c0` after P-009/P-011, `27e0a3f9f318c6ed` after P-010, `40b4d352b3931f29` after Fire F1, `fcc1c3c1ff6b32fe` before Fire F1, `98b2e00d9babe167` before roster_numbers_1, `3c51166b41f970cb` before Earth E1).
2. Unity: enter Play Mode with the default script and no input. The final hash it logs must be the same.
3. If they differ, stop and report it in `STATUS.md` before building anything. A mismatch means Unity and the headless run have diverged, and every later check would be meaningless.

## 5. What to build, in order

All of it is specified in `rts/docs/specs/player_interface.md`. Build one package at a time; each has its own Play Mode check.

| Order | Package | Makes usable | Waits on the cloud side? |
| --- | --- | --- | --- |
| 1 | UI-0 | One command path, a line showing why an order was refused, session recording for `ReplayCheck` | No |
| 2 | UI-1 | Resource, supply and clock bar; selected-unit panel | No |
| 3 | UI-2 | Train buttons, queue, greyed buttons for missing prerequisites | No |
| 4 | Research panel | Research buttons on the two tech buildings (`research_and_unlocks.md` section R1.10) | No; it is the train order with a research ID, so it follows UI-2 directly |
| 5 | UI-3 | Build menu with ghost placement | No; uses I1 in section 6 |
| 6 | UI-4 | Wall and gate drag | No |
| 7 | UI-5 | Downdraft and the wave | No; uses I2 and I3 in section 6 |
| 8 | UI-6 | Fog of war drawing | No |
| 9 | UI-7 | Combat, flood and terrain event drawing | No |
| 10 | UI-8 | Timeline bar and cycle pick | No |
| 11 | UI-9 | Core capture display | No |
| 12 | UI-10 | Surrender and match end | No |

Later, each needing its own short spec: menus and skirmish setup against a local AI, map picker, replay playback, cancel buttons and rally points (section 6).

## 6. Interface support from the cloud side (on `main` since 21 Nov)

Spec: `rts/docs/specs/interface_support.md`. All five items are built, reviewed and merged; the signatures below are as they are in the code.

| Item | What it gives Unity | Used by |
| --- | --- | --- |
| I1 | `EconomyRules.PlacementProblem(sim, player, definitionId, tileX, tileY)`: the reason a structure cannot go on a tile (null when it can), the same answer the build order would give; hides what the player's team cannot see | UI-3 ghost colour and tooltip |
| I2 | `FloodingMechanic.PreviewWave(sim, viewer, caster, target, area, floods)`: fills the tiles a wave cast would cover and flood; returns a refusal reason for a caster the viewer does not own. Call it between steps, on the thread that steps the simulation | UI-5 cast preview |
| I3 | Display names and descriptions for Downdraft (`grounding_ability.display_name`, `.description`) and the wave (`wave_display_name`, `wave_description`), in the unit data | UI-5 button text |
| I4 | `CancelProductionCommand(tick, issuer, sequence, producer, index, definitionId)`, full refund, for units and research; `ProductionCancelledEvent` | A cancel button on queue entries (after UI-2) |
| I5 | `SetRallyPointCommand(tick, issuer, sequence, producer, clear, point)`; a newly trained unit walks to the point; read `Unit.HasRallyPoint` and `Unit.RallyPoint` to draw it (own units only) | Right-click with a producer selected (after UI-2) |

## 7. Rules that are easy to break

These are in `CLAUDE.md` and section 1 of the interface spec; they are repeated here because each one silently breaks determinism or the architecture.

- **Commands are the only way in.** Every player action is a command through the one path UI-0 builds. Never change simulation state from `execute_code`, a MonoBehaviour or a public mutator. In Play Mode drive the game with `simulate_key_press`, `simulate_mouse_click` and `simulate_mouse_drag`; `execute_code` may only read.
- **No game number lives in Unity.** Costs, build times, ranges, queue length and timers are read from the simulation's definitions and tuning when drawn. Unity holds layout, colours, key bindings and text only.
- **No unit or faction ID in Unity code.** Button lists come from data (`Trains`, `Researches`, the faction's unit list). A grep for `"skai.` or `"water.` under `rts/src/Game` must find nothing.
- **No float in a command.** Build points with `Fix64.FromFraction` from integer cells, as `SelectionController` already does.
- **Never edit `.unity`, `.prefab` or `.asset` files as text.** The HUD is built from code at run time (`AutoBootstrap.EnsureHud`), one Canvas, reference resolution 1920 x 1080 landscape. Skip the phone-only checks of the Funplay UI skill.
- **Do not edit `rts/src/Sim`, `rts/src/Net`, `rts/src/Replay` or `rts/src/Ai`.** If the interface needs something the simulation cannot answer, write it under "Needed from the cloud session" in `STATUS.md` and build around it.
- **Documentation standard:** every new file opens with its path; every member and local says what it holds, its unit and its range.

## 8. Open questions (defaults are applied; the developer may change them)

| Question | Default in force |
| --- | --- |
| Keys and screen layout | Placeholders in the table at the end of `player_interface.md` |
| A button the player cannot afford | Still clickable; the simulation refuses and the message line says why |
| Fog: remember enemy buildings seen once | Not in UI-6; added later as renderer memory |
| Enemy cycle pick shown before the lock | No; shown at `CycleWarningEvent` |
| Where refusal texts live | One C# table in `rts/src/Game` for now |
| Build order onto an unseen tile reveals a hidden enemy through its refusal | Left as it is for now; the cloud session has recommended closing it |
| A worker rallied onto a resource field | Walks there; does not start gathering |

## 9. When you finish a package

- Commit to `main` with the two check results in the message: the Unity-against-harness hash, and `REPLAY OK` from `rts/tools/ReplayCheck` on the recorded session.
- Add a line under `[Unreleased]` in `rts/docs/CHANGELOG.md`, and update the step 9 row of `rts/docs/STATUS.md` in the same commit.
- Pull `main` before the next package; the cloud session is pushing simulation changes in parallel, and a hash that moved will be listed in `STATUS.md`.

## 10. Not for this handoff

Unit models, rigs and art import; Steam transport and lobby; the campaign layer; Earth and Fire. None of them blocks making the existing features usable.

## Skirmish menu default profile (14 Dec 2026, skirmish CPU plan step 1)

`SkirmishSetup.FirstProfile` now returns `AiDifficulty.ProfileFor(_profiles.Values, AiDifficulty.Standard, factionId)` (new file `rts/src/Ai/AiDifficulty.cs`, profile key `skirmish_difficulty`). Before, Skai and Water CPU slots defaulted to the test profile `abl_s2_blind`. The edit was made from the cloud session and has not been compiled or run in Unity. For the PC session to check, in Play Mode:

- A new skirmish shows `aggressive_s5` on every CPU slot for all four factions; cycling a slot's faction away and back, changing the map, and switching a slot from Human to CPU all keep `aggressive_s5`.
- The profile ID that reaches `SimulationHost` (the `aiSlots` entry) is `aggressive_s5`, not only the label.
- Since 14 Dec 2026 the Standard profile is `aggressive_s5_rxdd`, not `aggressive_s5` (the `skirmish_difficulty` line moved, developer's decision). The two checks above now expect `aggressive_s5_rxdd` on every CPU slot and in the `aiSlots` entry; no Unity code change is needed because `SkirmishSetup.FirstProfile` reads the key.
- Left for the PC session: hide profiles without `skirmish_difficulty` from the profile button unless a developer control is held, show "Standard" beside the ID, and write the difficulty and profile ID to the match log.

## Earth and Fire models (14 Dec 2026)

31 static FBX files were added to `rts/src/Game/Assets/Resources/Models` (`earth.*.fbx`, `fire.*.fbx`, including `earth.titan.uprooted` and `fire.caldera.uprooted`) without `.meta` files. `ModelLibrary` picks them up by data ID, so Earth and Fire stop drawing as cubes once Unity has imported them. Steps and checks for the PC session are in `rts/docs/art/models/earth_fire_v2/README.md` ("For the PC session"): import, run RTS > Apply Model Import Settings, review its changes to the existing models, commit the new `.meta` and material files, then check HQ state swap, facing, wall spacing and selection rings in a skirmish. The models have no rig or clips.

## Web build and one-click desktop build (14 Dec 2026)

The developer asked whether the game can be played in a browser instead of downloading the project. Today it cannot: the game runs only in the editor, and a player build needs a manual copy of `rts/data`. This section asks the PC session for (1) a build step that packs the data automatically, which also makes desktop builds one click, and (2) a WebGL build of skirmish against the CPU. Everything here is in `rts/src/Game`, so it is yours. Nothing in `rts/src/Sim`, `rts/src/Ai`, `rts/src/Net` or `rts/src/Replay` should need to change; if something there blocks you, stop and report it instead of editing it.

### What blocks a web build now

| Where | What it does | Why it fails in a browser |
| --- | --- | --- |
| `SimulationHost.ReadDataFiles` (`Bootstrap/SimulationHost.cs`, about line 1653) | `Directory.GetFiles` and `File.ReadAllText` over the data folder | A WebGL player has no directory listing and cannot read StreamingAssets with `System.IO` |
| `SimulationHost.ResolveDataDirectory` (about line 1631) | Returns `streamingAssetsPath + "/data"` in a player | In WebGL that is a URL, not a folder |
| The command script load (about line 1627) and the mission load (about lines 802 and 823) | `File.ReadAllText(path)` under the data and campaign folders | Same |
| `MainMenu.StartTutorial` (`Hud/MainMenu.cs`, about line 77) | `Directory.GetFiles(<campaign>/missions, "*.json")` | Same |
| `ReplayFiles`, `ReplayList` | Read and write `persistentDataPath/replays` | Works in WebGL (a virtual file system kept in the browser), but files are per browser and may not survive a cleared cache |

Checked from the cloud side: no thread, task or timer in `Assets/Scripts`; `Rts.Game.asmdef` references `Rts.Sim`, `Rts.Replay`, `Rts.Ai`, `Rts.Campaign`, UI and the Input System only (no `Rts.Net`, no Steam). The simulation itself has no file, thread or clock access by rule.

### Recommended approach (your call if you see a simpler one)

Pack the data into one generated asset that every platform can load synchronously, so the loader keeps its shape and no code path becomes asynchronous.

1. **Build step.** An editor script implementing `IPreprocessBuildWithReport` (in `Assets/Scripts/Editor`) that reads every `*.json` under `rts/data` and `rts/campaign`, and writes one pack file under `Assets/Resources` (for example `GameData.bytes`, loaded as a `TextAsset`). Each entry is the path relative to its root with `/` separators and the file's exact bytes. Add the generated file and its `.meta` to `.gitignore`, as `StreamingAssets/data` is now, and delete the old manual-copy instruction from `rts/docs/UNITY_SETUP.md`.
2. **Loader.** In a player (not the editor), `SimulationHost` builds its `List<DataSourceFile>` from the pack instead of the disk, in ordinal path order as now. The command script, the mission files, the mission inputs and the mission list in `MainMenu` read from the same pack. The editor keeps reading `rts/data` directly, so nothing changes for daily work. The Inspector override keeps working on desktop.
3. **Bytes must be exact.** The content digest is computed from the file text, and every state hash includes it. Do not re-serialise, trim, re-encode or normalise line endings when packing. A length-prefixed binary layout avoids escaping problems; the files contain `//` comment lines, so do not run them through a JSON writer.
4. **WebGL target.** Add the WebGL build support module, IL2CPP, and start with Managed Stripping Level "Minimal". If a faction mechanic, replay codec or script parser goes missing at run time, it was stripped: fix it with a `link.xml` that preserves `Rts.Sim`, `Rts.Ai`, `Rts.Replay` and `Rts.Campaign`, not by changing those assemblies.
5. **Funplay.** `com.gamebooom.unity.mcp` is editor-only and must not be in any player build. Check the build report.

### Acceptance checks

1. **Desktop, one click.** With no `StreamingAssets/data` folder present, File > Build produces a Windows player that starts a skirmish. No manual copy.
2. **Same hashes.** The desktop player and the WebGL player, playing `scripts/economy_smoke.json`, print the same state hash as `dotnet run --project rts/tools/BalanceHarness -- --data rts/data --script rts/data/scripts/economy_smoke.json` on the same commit. Compare with the harness output of that commit, not with a number written in a document: every pinned hash is about to move (P-013 option C, Water dry-ground speed, is being merged).
3. **Skirmish in the browser.** In Chrome and Firefox: main menu, skirmish setup with each of the four factions against a Standard CPU (`aggressive_s5_rxdd`), play to a result, back to the menu, start a second match. No exception in the browser console.
4. **Frame rate.** Report the frame rate and the time per simulation step in a late skirmish (both sides near the supply cap) in the browser and on desktop. The simulation uses 64-bit fixed-point maths and the AI thinks on the main thread; nobody has measured either in WebAssembly. If the browser cannot hold the tick rate, report the numbers; do not change the tick rate, the AI think interval or any tuning value to compensate (those are simulation data).
5. **Input.** Check every binding in the browser and list the ones the browser takes first. Known risks: `Ctrl` + a digit (Chrome switches tabs and a page cannot stop it), `F10` (the game menu key in `GameMenu.cs`), `F8` (fog toggle), `Tab`, `Esc` (also leaves fullscreen), right-click (context menu) and edge scrolling when the pointer leaves the canvas. For each one that is lost, add a second binding in web builds only and list it in your report; do not remove the desktop binding.
6. **Screen.** The HUD uses a 1920 x 1080 landscape reference. The canvas should scale to the window, with a fullscreen button; check 1366 x 768.
7. **Missions and replays.** Either the tutorial and the replay list work in the browser, or their menu entries are hidden in web builds and the report says so. Skirmish is the goal; these are optional.
8. **Size.** Report the compressed download size. `Assets/Resources/Models` is 59 MB of FBX before import and everything under `Resources` ships. If the build is over about 100 MB compressed, say what the largest items are; do not delete or regenerate any model without the developer's say.

### Hosting (the developer decides; do not publish without being asked)

Putting the build on any website makes it public or at least shareable, so where it goes is the developer's decision. For a first test, serve the build folder locally (`python -m http.server` in the output folder, with compression set to Gzip or "Decompression Fallback" on, because a plain file server does not send the Brotli header). Options to offer afterwards: an itch.io page set to restricted or draft, or any static host. GitHub Pages also needs the decompression fallback.

### Not in scope

- Multiplayer in the browser. The network layer is lockstep over Steam (`rts/src/Net`), which a browser cannot use; the web build is single-player.
- Any change to simulation, AI, tuning or data files to make the web build faster.
- Mobile browsers and touch input.
- An automatic build in CI.

### When you finish

Report: the files you changed, the two hashes from check 2 beside the harness hash, the numbers from checks 4 and 8, the lost bindings from check 5 and what replaced them, what you hid, and what you did not check. Update `rts/docs/UNITY_SETUP.md` (the data paragraph and the "Desktop players only" sentence) and `rts/docs/CHANGELOG.md` in the same commit.

## Solstice V18 art integration and Wave presentation

Use the [Solstice V18 implementation plan](https://github.com/Smoketsu/RTSGame/blob/review/art-v18/rts/docs/SOLSTICE_UNITY.md) for work item 3 of the skirmish plan. This supersedes its V16 archive instructions. The PC session owns Unity import and presentation. The headless session owns CPU experiments, balance comparisons and simulation review.

- **Existing PC worktree first.** The developer chose the original two-tick ranged delays. Save any local edits and close Unity. In `pc/solstice-v18` run `git fetch origin review/art-v18`, `git merge --no-edit origin/review/art-v18` and `python rts/tools/Solstice/setup.py --timing-only`. This brings in `e0d063e` and updates the local presentation without reimporting the releases. Check the 18 profiles, verify the shell opens on tick one and lands on tick two, refresh player data, and rerun the siege and replay checks before the next build. Existing previews still use the earlier timing.
- For a fresh worktree at `origin/review/art-v18` only, with Unity closed, place the owner's original `RTSGame-Unity-V11.zip` and `Solstice-Unity-V18.zip` in Downloads and run `python rts/tools/Solstice/setup.py` from that worktree. The release assets and presentation files are installed locally. Do not reapply the archive patches.
- The longer delays from `5155639` are retired. The terrain rules (`b4bbce1`) remain separate for the harness comparison and determinism review.
- **Work item 4, presentation:** play the Tidecaller support take on `WaveCastEvent`, with no simulated shot and no extra flood.
- **Report back:** imported counts against the plan's (63 models, 202 clips, nine pools, 33 destruction plans, 18 ranged profiles), which checks passed, and the branch name.
