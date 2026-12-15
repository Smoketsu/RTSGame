# Solstice combat clarity

## Handoff to the Unity session

This pass extends the battlefield overlay. It changes the presentation of existing events and commands. It keeps the simulation, data, cooldowns, targeting rules, match recording, camera and player key bindings intact.

Start with the corresponding command HUD integrated. The V18 PC line uses `5dc307e` from `review/solstice-command-hud-v18`. The mainline and WebGL line uses `f524ab9` from `review/solstice-command-hud`. See `rts/docs/SOLSTICE_HUD.md` for those prerequisites. Keep local V18 models, effects, timings and renderer changes.

**Choose one patch** from the extracted archive. If this code already came through a Git commit, skip the patch step.

| Current worktree | Apply once | Contents |
| --- | --- | --- |
| Command HUD through phase 4 | `Solstice-Combat-Clarity.patch` | Both battlefield passes, 19 Unity files including metadata |
| Command HUD plus the first battlefield pass, including BattlefieldOverlay and ControlGroupStrip | `After-Battlefield.patch` | Combat clarity only, 10 Unity files including metadata |

Save current work, close the editor, and run the following from the repository root. Adjust the path to your extracted archive and select the matching filename.

```powershell
$Patch = "C:\Downloads\Solstice-Combat-Clarity-Unity\Solstice-Combat-Clarity.patch"
git status --short
git apply --check $Patch
if ($LASTEXITCODE -eq 0) { git apply $Patch }
git diff --check
git status --short
```

If the check fails, review the conflicting local changes and merge the corresponding hunks manually. The full patch keeps EventView's original world health lines as a fallback. Preserve the local PC health fill draw order. No scene, prefab or package edits are needed. The archive includes the earlier battlefield notes for reference, with this document taking precedence.

## Player cues

| What the player sees | Meaning |
| --- | --- |
| Red exclamation beside an owned unit | A visible ranged attacker fired at it. The cue ends at the last scheduled impact tick. Immediate and melee hits skip this step. |
| Ivory strip behind a shrinking bar | Health lost during a roughly 0.75 second window of simulation time. Multiple hits on one unit share the strip. Current HP is the colored fill. |
| Blue line above the dome bar | A shield absorbed damage. The dome owner gets the cue. An absorbed hit alone adds no HP loss. |
| Downward arrow over a baseline, twin left chevrons, blue diamonds | Grounded, slowed and drench stacks respectively. Up to three diamonds fit. Inspect the individual unit for exact details. |
| Two white brackets beside a selection ring | The portrait currently under the pointer or focused by navigation. It must still belong to the selection, be visible and be on screen. |
| Group row beneath portraits | Distinct owned units recently hit, grounded, slowed or drenched. Members past the visible portrait slots count. A unit can belong to several columns. |
| Aiming crosshair, clock, barred circle | Available, recharging, or invalid at this point. The banner explains range and direction errors. A ready ground pulse can still have zero visible targets. |

Grounding uses the exact fixed-point target and each visible enemy flyer's radius. Grounded flyers can receive a refresh. Wave uses the simulation's team-limited preview and counts visible tiles that would gain water. Grey tiles show the rest of the area. The preview updates when the direction sector, origin tile, caster, viewer or match changes, on rewind, and about four times per simulation second while stationary. This avoids building the full flood field every rendered frame. The simulation still validates submitted casts. Escape and right click cancel.

## Unity acceptance checks

1. **Skai against Water** — Select a group, hover a portrait and watch the corresponding brackets. Ground one flyer, drench another and apply slow. Move them under the timeline and Core widget. Check the condition symbols clear those panels, including when cycle choices appear. Confirm the HUD remains clickable.
2. **Earth and Water shields** — Watch a Guardian or Shellback absorb a hit. Break the dome and repeat. Verify the blue cue belongs to the dome and the white strip appears only for confirmed HP loss. Verify a volley on one unit counts as one unit hit.
3. **Cast preview** — Use Downdraft and Gravity Pull exactly at range and just beyond it. Cast, enter targeting again and check the countdown. Hide an enemy flyer in fog and confirm it leaves the visible count. Aim Wave on the caster, then rotate the cursor across a direction boundary within one tile. Move the Tidecaller under a stationary cursor and confirm the strip follows. Cancel over the command card and verify the preview clears.
4. **Dense engagement** — Use groups of 9, 24, 50 and several hundred, including a low-health unit at the end. Test at 720p, 1080p and ultrawide. Review clumping on cliffs and at the camera edge. The mesh has three candidate label positions, a 384-slot collision buffer and a vertex cutoff that leaves room for orders. It may omit individual bars or rings. Inspected, endangered and affected selections get the first available space. Group counts remain independent of the mesh.
5. **Perspective and timing** — Pause, seek backward, switch replay viewers, exit a match and reload. Check no previous perspective carries forward. Check hidden attackers never give a new early warning. Test F10 reduced motion. Short flight times can make an incoming cue last only a frame or two.
6. **Profile** — In Unity Profiler inspect Canvas rebuilds, label projection and Wave preview allocation on the largest playable map. Check real model bounds and any local presentation overrides in Play Mode before accepting.

## Verification scope

Non-editor runtime scripts were compiled against Unity 6 references for desktop, the WebGL compilation symbol and the V18 worktree. A separate .NET harness exercised real simulation types and HUD code with staged events, camera poses and UI substitutes. The preview uses the project's rendered models in fixed scenes and HUD snapshots. The video holds brief states for inspection. Timing, performance, particle overlap and live input still require Unity Play Mode checks.
