# Solstice battlefield alerts and camera controls

## Unity handoff

This is the third battlefield pass. The new code is confined to HUD scripts and metadata. It uses the existing game camera, player ownership checks, control groups and simulation events. It introduces no changes to rules, command timing, balance, maps, input bindings files, prefabs or saved games.

**Apply one patch** from the ZIP, based on the contents of the Unity worktree. Skip the patches if these changes arrived by Git. Preserve any local model, renderer, timing and effects updates.

| Starting point | Patch | Included |
| --- | --- | --- |
| Menu and four-phase command HUD integrated, no BattlefieldOverlay yet | `Solstice-Battle-Alerts.patch` | All three battlefield passes, 26 Unity files |
| BattlefieldOverlay and ControlGroupStrip, no CombatSignals yet | `After-Battlefield.patch` | Combat clarity and battle alerts, 17 files |
| CombatSignals and AimGuide present, no BattleWatch yet | `After-Combat-Clarity.patch` | Battle alerts and rally flags, 9 files |

If the HUD is missing, complete the HUD integration first using `rts/docs/SOLSTICE_HUD.md`. Its V18 PC base is `5dc307e` and its mainline/WebGL base is `f524ab9`. Save current work and close Unity. Run these commands from the repository root after adjusting the patch name and path.

```powershell
$Patch = "C:\Downloads\Solstice-Battle-Alerts-Unity\Solstice-Battle-Alerts.patch"
git status --short
git apply --check $Patch
if ($LASTEXITCODE -eq 0) { git apply $Patch }
git diff --check
git status --short
```

If the check fails, reconcile changed hunks with the actual local versions. Keep any local EventView health fill ordering. The earlier notes in this archive describe the first two passes. Use this document for current installation paths and new behavior.

## Player controls

| Input or indicator | Behavior |
| --- | --- |
| Click an alert | Center on the position of a recent hit to your unit or structure. A short lettered ring identifies the reported point. |
| J or click the alert header | First jump favors headquarters, then units at or below 25% health, then other damage. Further jumps cycle through active letters. |
| Shift + J or Return view | Restore the original camera focus. It stays available for 15 simulation seconds after the latest jump. Camera zoom and selection stay under player control. |
| A, B, C | Matching identifiers on the alert list, minimap and offscreen arrows. The letters identify locations. They are not shortcuts. |
| Mint rally flag | The selected producer has a confirmed destination. A mint flag and chevron indicate an offscreen destination. The minimap marks it too. |

A jump moves the camera only. It does not select or issue a command. F10, confirmation and end screens block jumps. The shortcut also stays out of build placement, spell targeting, mouse drags and replay controls.

## Tuning and limits

- **BattleWatch** stores up to three recent locations. It combines nearby hits within seven tiles, limits changes to a group's label, and retains a site for nine simulation seconds after its last report. A fourth site can displace a less urgent or aging entry. Audio uses a separate global five-second cooldown. Other messages stack beneath the cards.
- Locations are victim-side snapshots. They never track an attacker. A lethal first hit can use the friendly unit's final visible pose before its model is released. If no pose was available, an alert sound can still play without a location. Viewing a different player, changing matches, entering playback or rewinding clears this state.
- **FieldDirections** positions bearings in the existing overlay and reserves space beside the alert tray. Nearly parallel arrows spread along the edge, then move inward. Some badges may be omitted if no free position remains. The minimap and cards still identify the reported fights.
- Up to eight distinct rally destinations are flagged for owned, selected producers. Shared points use one flag. Existing world lines remain in place. A recent command acknowledgement is temporary. A persistent flag requires a confirmed rally point.
- The HUD uses high-contrast letter shapes as well as color. F10 reduced motion fixes the minimap pulse radius and freezes the countdown strip while alerts still expire normally.

## Unity acceptance checks

1. Launch a live Earth vs. Fire match. Select a group at the crossing. Damage the Titan, a distant Quarrier and a separate Gravity Spire inside five seconds. Verify three alerts coexist while the attack sound stays throttled. Try the same setup with each other faction as the local player.
2. Press J three times. Match the arrival letter and the minimap camera frame to each site. Return using Shift + J. Repeat by clicking each card. Verify the original selection and outstanding orders survive. Pan and change zoom while away.
3. Trigger many nearby hits, a fourth engagement, a lethal first strike and a unit moving after a hit. Confirm letters remain stable, a moving enemy never becomes a tracked target, and active reports expire in simulation time.
4. Place two producer rallies on the same tile, then split them. Move a rally offscreen, move it back and clear it. Confirm there are no stale flags. Inspect camera edges at narrow, standard and ultrawide aspect ratios.
5. Check command-card tooltips, F10, attack-move, targeting, build placement, campaign messages, right-click minimap orders and reduced motion. Seek a replay backward and change perspectives. Check playback controls stay intact.
6. Profile canvas rebuilds and minimap redraws in a dense match with all three alerts and eight flags. Check the actual camera pan and model poses on V18 hardware.

## Validation performed outside the editor

Runtime C# compilation against Unity 6 references passed for desktop, WebGL compilation symbols and the V18 worktree. Both Git lines and the PC health-order variant accepted all three patch paths. A .NET harness exercised the project HUD and simulation types with staged events, camera and UI substitutes. It checked location grouping, priority, click and keyboard controls, return timeout, ownership, replay reset, overlapping bearings and rallies.

The walkthrough and browser preview use fixed renders of the game models and HUD snapshots. They hold moments for inspection and demonstrate the camera jumps. The two rally scenes explicitly select the Titan. Live Play Mode, actual input routing, framerate and camera feel still need review.
