<!-- rts/docs/SOLSTICE_HUD.md -->
# Solstice command HUD

## Integrate from Git

The Unity PC session already has the V18 menus at local commit `50e8db7`. On its existing `pc/solstice-v18` worktree, save current work and close Unity. From a clean working tree, take only the HUD commit on top of the menus.

```powershell
git fetch origin refs/heads/review/solstice-command-hud-v18
if ($LASTEXITCODE -eq 0) { git cherry-pick FETCH_HEAD }
```

The PC branch is one commit beyond `8709b1a`. Keep the private model imports, two-tick timing, tutorial fixes and local health-bar fix. Run the Play Mode checklist below in the existing worktree. The PC branch contains no private release bundle.

For desktop mainline and WebGL, the branch `review/solstice-command-hud` includes the menu base. If `f76ad1d` or its equivalent is already integrated, take the HUD-only range.

```powershell
git fetch origin refs/heads/review/solstice-command-hud
if ($LASTEXITCODE -eq 0) { git cherry-pick f76ad1d..FETCH_HEAD }
```

If the checkout already contains part of the HUD, compare the installed changes before selecting the remaining commits or use one applicable ZIP upgrade below. Skip the ZIP when integrating through Git.

## Integrate from the ZIP

Use the Solstice menu foundation first. This HUD depends on MenuArt, Space Grotesk and the Book icon. The ZIP is a presentation update. It keeps the existing simulation, game data, scene and prefab setup.

| Current checkout | Patch to use from the ZIP |
| --- | --- |
| V18 PC menus at `8709b1a`, mainline menus at `f76ad1d`, or equivalent menu changes | `Solstice-Command-HUD.patch` includes all four HUD phases |
| Phase 1 already applied at `c5512ed` or equivalent | `After-Phase1.patch` adds the command layout, faction styling and feedback |
| Phase 3 already applied at `730fc3f` or equivalent | `After-Phase3.patch` adds the sound, motion and performance changes |
| All HUD changes already present | Skip patching and run the checklist |

1. Save the current working copy, close Unity and extract the ZIP outside the project. Work on the same branch as the menu integration. Apply one patch only. In PowerShell from the Git root, set the path to the chosen patch.

```powershell
$Patch = "C:\Downloads\Solstice-Unity-HUD-Phase4\Solstice-Command-HUD.patch"
git status --short
git apply --check $Patch
if ($LASTEXITCODE -eq 0) { git apply $Patch }
```

2. If a local change prevents application, compare the affected hunks with the exact files in `overlay`. Merge them while keeping any local input, tutorial and timing changes. Do not overwrite local work with the entire overlay. All three patches cover only the Unity Assets tree and preserve existing script GUIDs. The editable symbols under `source` and this guide can live outside Assets.
3. Open `rts/src/Game` with the Unity version in ProjectSettings/ProjectVersion.txt. Let Unity import the textures and scripts. AutoBootstrap creates the panels at runtime. Confirm all portraits load, the trim renders on all four sides and decorative layers pass pointer events through.
4. Run the checklist below in Play Mode. Compare the desktop Game view with a standalone V18 PC player. Test a clean WebGL build for mainline. Capture the actual HUD in a busy match, including a crowded queue and a group selection, before approving the integration.

## Sound and motion

Press **F10** during a live game. The match keeps running. HUD sound cycles through Off, Low, Medium and High. Motion switches between Full and Reduced. The defaults are Medium and Full. Both settings are local PlayerPrefs and persist across scene loads. They leave the simulation clock, input rules and other audio alone.

- GameMenu creates one HudFeedback component on the HUD. The five 2D voices separate selection, commands, ready notices, major events and attacks. They play the 15 WAV clips under `Resources/Solstice/Sounds`. Check that a custom camera scene has one active AudioListener. The bootstrap scene includes one.
- The selection cue follows the faction. Hover stays silent. Ability readiness sounds once when a single caster stays selected through the cooldown. A and S notify the card after the existing input handler acts. The card only acknowledges the key, so there is no second gameplay order.
- The front health bar changes immediately. The strip behind it holds for 100 ms and recedes over 520 ms. It turns gold when current HP is low enough for the front bar to turn red. Changing the unit, healing or rewinding resets the strip.
- Reduced motion removes the damage trail, command pulse, entrance slides and drifting accents. The alert marker keeps a fixed radius for its five seconds. HP, ability cooldowns, timers and queue progress continue to show live state.
- The ZIP includes an optional `source/build_hud_audio.py`. To edit the bank, install NumPy and SciPy in a Python environment and run `python source/build_hud_audio.py regenerated` from the extracted folder. Compare the 15 outputs before replacing WAVs. Retain Unity metadata. Unity does not require Python.

## Layout and selection

- The four 4-by-4 sheets map 59 IDs to portraits. RosterArt reads inset cells, with no runtime slicing or pixel copying. Skai includes Build and Downdraft. Earth includes Gravity Pull. Wave uses its own texture. Fire's last two cells are spare illustrations. Eight research plans show a tinted unlock portrait with a book tab.
- SelectionPanel shows the selected unit, current health, existing statuses and a faction readout. Group icons keep the original order and individual health bars. The default layout displays 24 icons and an overflow count.
- CommandCard uses the same training, placement, research, cancellation and ability handlers as before. Compact costs show common, rare, population and seconds. Detailed tooltips spell out the values. The small book tab also distinguishes research in the queue.
- HudHint reads base combat stats, legal target layers, armour matchups and structure modifiers. Damage factors describe the base matchup. Elevation, transient buffs, air-specific modifiers and other live effects can change the final result.
- FactionMeter reads the simulation clock and faction state. Fire reports Burnout availability and health cost. Earth reports the strongest resistance. These displays add no new orders. Unsupported units fall back to armour and sight. The HUD uses the existing 1920 by 1080 expanding canvas.
- The minimap marks visible common and rare deposits. A local damage notice pulses the map for five seconds. The two shortcuts beside the map select and centre an idle worker or the HQ. They cancel placement and targeting, and are disabled during replay.
- The resource strip counts deposits over the last 60 seconds of match time. It excludes spending and refunds. At startup or after a rewind it shows the observed part of the window. The cycle bar shows the current event, next pick, lock, shift and tide where available. Core control sits below it.
- Eligible selections expose Attack move and Stop through the existing command path. The command grid adds radial cooldowns, queue time remaining, progress and a hover cue for queue cancellation. The four sliced frames share a layout. Small faction accents follow the match clock.
- Symbols are supplied as editable SVGs in the package. Keep them outside Assets. The Unity textures have already been exported.

## Play Mode checklist

| Case | Expected result |
| --- | --- |
| Skai worker and production | B opens the building grid, Esc closes it. Confirm placement and wall dragging. Select Windspire, hover locked Stormcaller, research its plans at Storm Spire and verify the lock clears. |
| Skai movement | Move, stop, slow and ground a unit. Compare stacks, partial progress and bonuses with the simulation. Check the meter on a building. |
| Abilities | Target Downdraft, Gravity Pull and Wave. Check the correct artwork, target preview, cancel path, cooldown and ready state. |
| Water, Earth and Fire | Check both directions of the tide, mixed damage resistance and decay, then Burnout at insufficient health, during the burst and during cooldown. Test HQ armour in both states. |
| Queue | Queue two different units. Cancel an entry and check its identity, refund and progress. Confirm the research tab is distinct. |
| Group and pointer | Select 25 or more units. Check hover, death, deselection, moving from a disabled slot to the field, and opening the match menu. Hints must disappear and must never intercept a click. |
| Minimap and shortcuts | Verify explored versus visible resources, camera outline, map drag and order targeting. Test damage alerts, rapidly cycling idle workers, loss of HQ and cancelling an active placement or ability from a shortcut. |
| Orders and alerts | Compare mouse Attack move and Stop with A and S. Check mixed groups, targeting cancellation and hotkeys after a button click. Confirm alerts belong to the current viewer and disappear after a replay switch or rewind. |
| Economy and cycle | Deposit both resources, wait 60 match seconds and check expiry. Verify low supply and supply cap. Check cycle lock, next event, Core contest and the no-tide layout. |
| Sound and motion | Use F10 to cycle all levels. Mute during a tone. Restart the match and check both preferences. Test on PC and in WebGL after a user gesture. Verify reduced motion leaves the warning marker visible. |
| Combat feedback | Take repeated hits, then heal, switch selections and cross 25% HP. Check the front bar responds immediately. Test a production burst during an attack. Check for one warning in five match seconds, no enemy notices and no HUD sounds during playback. |
| Input and cooldown | Exercise A, S, B and the corresponding buttons. Confirm one order per input. Stay on a caster until ready, then switch between ready and cooling units. Only the continuously selected caster should trigger the ready cue. |
| Display and performance | Test 1024 by 768, 1280 by 720, 1920 by 1080 and ultrawide. Check long labels, minimap clearance, tooltips, keyboard focus, F10 and replay. Profile HUD rebuilds and first-load texture cost in a full match. |

## Validation completed outside Unity

All three patch paths passed Git applicability checks against both menu revisions. The game scripts compiled against Unity assemblies for V18 PC, desktop mainline and mainline with the UNITY_WEBGL define. The checks exclude Editor scripts.

A separate C# harness used the simulation catalog and sample states with stand-ins for Unity UI, input and camera. It checked all 59 portrait mappings, group overflow, command dispatch, queue cancellation, income isolation and expiry. The offline viewer exposed 252 states. Chromium checks covered state reachability, canvas bounds, pointer interactions and page widths from 390 to 2560 pixels. At the 1920 by 1080 reference size, the longest building label and two cost strings shrink to about 12 pixels. Check those on a smaller display.

The same harness captured six five-second scenarios with the game HUD code and sample events. Checks covered simultaneous alerts, deduplication, settings reload, the health strip, command acknowledgement and cooldown readiness. Chromium decoded all 15 cues and exercised playback, stop and mute. Rebuilding the audio from the included Python source produced identical WAVs.

A .NET 8 comparison of SelectionPanel.Update with UI stand-ins used 128 selected units, 400 warm-ups and 2,000 measured updates per version. Managed allocations fell from 4,184 to 32 bytes per update for that unchanged selection. Both versions grouped the same test units in the same order before and after membership changes. This measurement covers a single method in the harness. Profile canvas rebuilds, allocations, frame time and the audio mixer in the Unity player before drawing conclusions about the whole game.

The companion viewer and video use staged scenes rendered with project models, sample values and scripted pointer movement. They demonstrate feedback timing and omit live battle simulation. The audio mix is for review. Unity playback levels, actual player input, imported textures and sounds, frame rates and player builds still need verification.
