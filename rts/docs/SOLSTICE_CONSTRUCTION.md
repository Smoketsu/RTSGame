# Solstice construction and base activity

This fourth battlefield pass adds placement feedback, site progress and production status to the existing command HUD. It uses the current simulation, models, faction frames and portraits. No balance, map, command format, prefab or scene changes are required.

## Integrate in Unity

Skip patching if the changes arrived through Git. Otherwise, save local work and close the editor. Select **one** patch from the archive by inspecting the scripts under `rts/src/Game/Assets/Scripts/Hud`. Each patch includes all remaining battlefield passes.

| Current HUD | Patch | Unity files |
| --- | --- | ---: |
| Command HUD complete, no BattlefieldOverlay | `Solstice-Construction.patch` | 34 |
| BattlefieldOverlay present, no CombatSignals | `After-Battlefield.patch` | 26 |
| CombatSignals present, no BattleWatch | `After-Combat-Clarity.patch` | 19 |
| BattleWatch present, no BuildGuide | `After-Battle-Alerts.patch` | 12 |

The command HUD bases are `5dc307e` on V18 PC and `f524ab9` on the desktop/WebGL line. Earlier setup is in `SOLSTICE_HUD.md`. Use this guide for the patch choice. The other guides describe controls from earlier passes.

From the repository root, adjust the path to your chosen patch and run the check before applying it.

```powershell
$Patch = "C:\Downloads\Solstice-Construction-Unity\After-Battle-Alerts.patch"
git status --short
git apply --check $Patch
if ($LASTEXITCODE -eq 0) { git apply $Patch }
git diff --check
git status --short
```

If the check fails, reconcile only the affected hunks. Preserve local model imports, terrain work, health fill ordering and renderer changes. The new SimulationHost accessor shares the existing ModelLibrary and scale setting. Reopen `rts/src/Game` and allow Unity to import the new scripts and metadata. AutoBootstrap already installs BuildPlacement on the HUD canvas.

## What players see

- Select a worker, open Build with B, and choose a structure. The ghost uses the model for that definition. A missing model leaves the plate, symbol and card. The card moves above the minimap when the pointer is near its usual position. Shift keeps placement active. Escape or right click cancels.
- A check means ready, a cross means blocked, a minus means the current budget or capacity is short, and an amber exclamation means unconfirmed. A wall tile occupied by a visible ground unit can clear before the worker arrives. Unseen enemies do not supply placement hints.
- A drop-off links to the closest visible, nonempty deposit. A static defence links to the nearest eligible base and shows the permitted radius. These are direct distances in tiles. Terrain and routing can increase travel time.
- Dragging walls and gates shows an estimate in drag order. The card totals eligible tiles and shows the shortage. Existing worker assignment can reverse chunks. Actual order, costs, visibility and availability at execution can change which segments finish. Releasing over a HUD control drops the drag.
- Blue plates mark pending sites. The worker readout separates travel and preparation. Gold bars show construction. Mint marks training and research. A paused HQ and a completed unit waiting for a free exit get distinct text and a striped bar. The queue uses the duration stored when each entry was added.
- Base Activity counts active jobs and displays up to three rows. Stalls come first, then site work, then production. The panel yields to mission objectives. Replay mode suppresses the construction layer. Existing selection, damage and status bars have first choice of space.

## Verification and Play Mode checklist

The non-editor C# assemblies compiled against Unity references for desktop, WebGL conditional compilation and V18 PC. A headless harness exercised the real economy queries, HUD and overlay with staged match data for all four factions, including hidden tiles, partially affordable walls, production, research and HQ transitions. Patch results were compared byte for byte on the two bases and the PC health-order variant. The interactive preview covers ten states per faction.

The preview uses the project FBX assets on staged terrain with captured HUD layers. It illustrates separate scenarios. It does not simulate movement, costs over time, pathfinding or Unity rendering. The video uses existing UI sounds for the walkthrough. No new sound triggers were added to gameplay.

Run these checks in the Unity Editor and a player build before merging.

1. On each faction, move between valid ground, an occupied tile, a resource and fog. Compare the post-order footprint and scale to the preview. Check the transparent material in the player build and a definition without an imported model.
2. Compare the same explored tile before and after an unseen unit moves onto it. Test out-of-sight wall drags and a line interrupted by a visible blocker. Check that the panel and markers never reveal a hidden unit.
3. Drag six wall tiles with four tiles of funds. Test reverse direction, several builders, Shift, Escape, right click, and releasing on the minimap. Confirm that the pointer stays clear of the card.
4. Watch a worker walk, prepare, and finish a structure. Cancel and destroy sites mid-build. Verify that stale bars clear, the worker label agrees with the order, and jobs beyond three still count.
5. Block a producer's exit, finish training, then clear a tile. Confirm automatic recovery. Uproot and reroot a producing HQ. Inspect a research queue and an entry with a custom duration.
6. Check campaign objectives, replay, health bars during combat, camera zoom, scene restart and end-of-match cleanup. Profile a long wall line and a busy base at 1280 × 720, 1920 × 1080 and ultrawide.
