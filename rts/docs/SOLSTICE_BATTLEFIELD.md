# Solstice battlefield readability • first pass

## Integration order

1. Integrate the command HUD first. The Windows worktree with the existing V18 menus can cherry-pick `5dc307ea122a5cd8158d85250742a37c00687e53` from `review/solstice-command-hud-v18`. Mainline and WebGL use `f524ab95964a1da1e9f8512d10cdb4733f738f76` from `review/solstice-command-hud` on the corresponding menu base. See `rts/docs/SOLSTICE_HUD.md`. Check the HUD independently and save the working tree.
2. Close the editor. Apply the optional battlefield patch from the Git root of the Unity worktree. Keep the PC session's local model, timing, hit effect, animation, WebGL and other presentation changes. The patch contains 13 Unity files including metadata. No scene or prefab edits are needed.

```powershell
$Patch = "C:\Downloads\Solstice-Battlefield-Unity\Solstice-Battlefield.patch"
git status --short
git apply --check $Patch
if ($LASTEXITCODE -eq 0) { git apply $Patch }
```

3. If the check reports a conflict, merge the affected hunk against the actual local version. Pay particular attention to LocalCommands, SimulationHost, SelectionController and EventView. Preserve the existing renderer setup and the health fill's draw order. EventView retains its original world lines as the fallback when there is no screen overlay.
4. Reopen the existing Game project. Test a live match, tutorial, and replay after import. Keep this change in its own commit so the HUD can be evaluated separately.

## What to look for

- Selected units have a hollow faction ring with a foreground diamond. The existing owner marker stays in place. More than 48 selected units use simpler circles. The drag selection and simulation rules are unchanged.
- Selected bars stay visible. Other visible units show bars for 1.5 seconds after taking damage. Bars have quarter divisions, a blue shield strip when applicable, a light tab for selected units, a blue tab for allies and a red diamond for opponents. Health changes from mint to amber at half and red at a quarter.
- Assigned groups appear above the selection panel. Ctrl plus a digit stores a group. A digit or a click recalls it. Hold Shift to add the group. The count follows living members. The underline indicates full, partial or no overlap with the current selection. Empty groups disappear. Group 0 follows group 9. When only one row of portraits is needed, the second row shows total current HP divided by total maximum HP and counts members at or below one-quarter HP. Shields are separate.
- New order marks distinguish movement, rally, gathering, attack move, a specific attack and an ability cast. A mark acknowledges submission. A rules rejection can still follow in the alert list. The newest mark lasts 0.82 seconds and stores one position. A group order creates one mark. During ability aiming the reticle turns amber on cooldown. The existing range and Wave area previews remain authoritative. F10 reduced motion keeps the mark at a fixed size.

## Unity checks before acceptance

| Check | Expected result |
| --- | --- |
| Camera and models | Pan and zoom at 720p, 1080p and ultrawide. Check air units, tall buildings, cliffs, construction and moving HQs. Inspect the label clearance above actual animated V18 renderer bounds. |
| Fog and playback | Damage an enemy and follow it into fog. Its bar must disappear and its last order marker must stay fixed. Switch replay perspectives and seek backward. Check no stale bars, group strip or order cues carry across. |
| Controls | Try 1, Shift+2, Ctrl+0, click recall during placement, keyboard and mouse attack move, ground and minimap orders, a mixed gathering group, Wave and Downdraft. Check exactly one gameplay submission per eligible unit. |
| Dense groups | Try 12, 13, 24, 25, 48, 49 and 128 units. The summary must give way to the second row. Check group loss, 99+ counts, shield depletion, low HP and the same grouping before and after recall. |
| Layering and cost | Confirm one set of rings and bars. The mesh ignores clicks and sits behind the HUD. Profile canvas rebuilds, frame time and allocations during a busy fight. Check casts while moving the cursor between the field and a HUD button. |

The overlay prioritizes selections, attempts three label positions and omits a bar if none fits. It bounds the single mesh to 384 placed bars and stops adding unit marks above 62,600 vertices, reserving space for order and aim graphics. Dense formations can therefore omit marks. Screen-space indicators can remain visible over scenery for units visible to their team. Review these tradeoffs on the real maps.

## Checks outside the editor

The game scripts compiled against the available Unity assemblies for V18, desktop and the WebGL define. The patch applied to both published HUD trees and a V18 fixture with the health-bar fix. A C# harness with Unity stand-ins exercised the drawing code, label limits, grouping, fog, replay suppression, health thresholds and order dispatch. In a synthetic 1,024-unit layout, 384 bars were placed and the sample mesh with two markers had 51,184 vertices.

The companion HTML viewer uses staged scenes with project models, sample HP and four group presets for each faction. The on-screen controls preview the graphics. The viewer does not simulate gameplay. Play Mode, real player builds and profiling are still outstanding.
