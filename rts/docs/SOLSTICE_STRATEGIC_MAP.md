# Solstice strategic map

This fifth battlefield pass adds an expandable map, three views, tile inspection and improved fog contrast. It changes presentation and HUD input only. Team vision, game rules, balance, simulation commands and replay format stay unchanged.

## Unity integration

Use this guide for patch selection. The earlier guides describe the controls included in previous passes. If Git already supplied these changes, skip patching. Otherwise close Unity, save local work, and select **one** patch based on the scripts present under `rts/src/Game/Assets/Scripts/Hud`.

| Starting point | Apply this patch | Files |
| --- | --- | ---: |
| Complete command HUD, no BattlefieldOverlay | `Solstice-Strategic-Map.patch` | 39 |
| BattlefieldOverlay present, no CombatSignals | `After-Battlefield.patch` | 31 |
| CombatSignals present, no BattleWatch | `After-Combat-Clarity.patch` | 24 |
| BattleWatch present, no BuildGuide | `After-Battle-Alerts.patch` | 18 |
| BuildGuide present, no StrategicMap | `After-Construction.patch` | 6 |

The full patch assumes command HUD base `5dc307e` on V18 PC or `f524ab9` on desktop/WebGL. Earlier projects should first follow `SOLSTICE_HUD.md`. The construction-only starting commits are `099bf75` and `4b134d7` respectively.

From the repository root, adjust the path and check before applying.

```powershell
$Patch = "C:\Downloads\Solstice-Strategic-Map-Unity\After-Construction.patch"
git status --short
git apply --check $Patch
if ($LASTEXITCODE -eq 0) { git apply $Patch }
git diff --check
git status --short
```

If the check fails, reconcile the affected hunks against local changes. Keep existing PC terrain rendering, art, input, model scale, health ordering and effects. Open `rts/src/Game` and let Unity import the scripts and their metadata. The existing Minimap creates the map and uses the same HUD canvas and artwork. No new prefabs or scene objects need manual wiring.

## Controls and visual language

- Press **M** or click **Map** above the idle worker shortcut. Press M again or choose Close to return. Opening the map preserves the selection. It does not pause the match.
- Click or drag on the map to pan. Right click retains ground and rally orders. With attack move armed, the initial left click issues that order. Placement, ability targeting and blocking menus suppress map interactions. Playback allows camera navigation and suppresses orders.
- **Forces** shows your team's units and structures, visible enemy counts, selection borders and faction-specific HQ crests. Circles and diamonds distinguish friendly and hostile mobile units. Squares represent structures. Owner colors follow the game palette. A segmented coral ring marks a contested Core.
- **Economy** highlights nonempty deposits in sight. Common deposits use mint circles and rare deposits use gold diamonds. The bar shows the fraction remaining. Parentheses give field counts and the values at right total visible stock. Hover the tile at the center of a marker for its exact amount.
- **Bases** shows the combined reach of the local player's completed drop-offs and rooted HQ. This is the simulation's base-radius rule for static defence placement. It does not grant ownership or predict all placement restrictions. Costs, caps, occupancy, routing and terrain still matter.
- Bright terrain is visible. Dim terrain shows the original explored map relief. Unexplored tiles remain dark. The mint portion of the coverage bar represents current visibility, with the blue remainder showing explored ground outside sight. Original relief deliberately excludes dynamic changes while out of sight. The shared Core objective stays public.

## Implementation and verification

Minimap owns both cached chart scales, input, camera frame, rallies and alert letters. StrategicMap generates the terrain, symbols, visible totals and local reach. MapPanel builds the buttons, key and inspection text. FogView adds an inward edge tint without reducing opacity on unexplored tiles, refreshes on viewer changes and reuses the mesh for elevation edits. Changes to water depth and scorch alone no longer rebuild the fog geometry. The world overlay still covers tile tops. Cliff sides and any custom terrain shaders need a visual check in the actual project.

Desktop, WebGL conditional and V18 PC non-editor assemblies compiled against Unity references. Five patches were applied against both corresponding starting trees and a PC health-order variant and compared byte for byte. A headless harness used the simulation with staged data, HUD scripts and stand-ins for Unity APIs. It covered all four factions on all four maps, visible stock and contacts, radius, hidden unit and terrain changes, observer reset, rewind, player switches, map toggling and order routing. The offline viewer passed 64 combinations and five viewport sizes.

The interactive HTML is a staged inspection tool. Switch map and faction, try M, inspect a tile, drag the camera frame or choose Close-up. The background is a fixed render of project models. Gameplay orders and world camera motion are available in Unity only. The walkthrough uses existing sounds as editorial cues.

## Before merging

1. In Play Mode test a large and a small map, each faction, wide and narrow aspect ratios, display scaling and zoom. Check the map against command groups, battle alerts, production UI and campaign overlays.
2. Test mouse and keyboard toggling, drag to each edge, right click, attack move, rally, cancellation, game menu, end screen and replay. Confirm one order per click and none when blocked. Confirm selected units are unchanged.
3. Compare normal vision, explored tiles and unvisited areas. Move an enemy out of sight and hide a depleted deposit. Toggle observer, change perspective while paused and seek backward. Confirm alerts and remembered terrain never expose fresh enemy information.
4. Flood and scorch a busy area, then raise and lower terrain. Check fog edges, cliff faces, map contrast and terrain update costs in the Unity Profiler. Check CPU and texture uploads on WebGL while panning with the large chart open.
5. Move and reroot an HQ, complete a depot, destroy it and compare the blue boundary against the placement preview. Confirm that hidden enemy bases never add coverage.
