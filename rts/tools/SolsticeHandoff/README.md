# Solstice | PC Unity handoff

**Use the current PC worktree.** This branch contains the V18 presentation baseline, the Sunderstep source kit and all 26 files in [the release inventory](packages.json). The new handoff commits only add tools, packages and references. Unity scene wiring and Play Mode review remain with the Windows session.

## Export the handoff

Run in PowerShell from the project root with Git and Python 3.11 or later. This keeps the active branch, scene changes and local asset metadata intact. No Git LFS or separate archive downloads are required.

```powershell
git fetch origin review/solstice-unity-handoff
if ($LASTEXITCODE -ne 0) { throw "Fetch failed" }
$drop = Join-Path $env:TEMP ("Solstice-" + [guid]::NewGuid())
New-Item -ItemType Directory -Path $drop | Out-Null
git archive --format=zip -o "$drop/tools.zip" FETCH_HEAD rts/tools/Sunderstep rts/tools/SolsticeHandoff
if ($LASTEXITCODE -ne 0) { throw "Export failed" }
Expand-Archive "$drop/tools.zip" $drop
$handoff = "$drop/rts/tools/SolsticeHandoff"
$packages = "$drop/packages"
$releases = "$drop/releases"
python "$handoff/reassemble.py" "$packages"
if ($LASTEXITCODE -ne 0) { throw "Package verification failed" }
python "$handoff/stage.py" "$packages" "$releases"
if ($LASTEXITCODE -ne 0) { throw "Staging failed" }
Write-Output $releases
```

The first script rebuilds each original file and verifies its SHA-256 against [bundles.json](bundles.json). The second extracts each archive separately and checks all 517 WAV files. The folders must be new. Keep the outputs outside Assets.

## Install only missing work

Close Unity, save local work and inspect the PC checkout first. The tested starting point is `review/solstice-battlefield-v18` at `e629e8c`, which already includes [menus](../../docs/SOLSTICE_MENUS.md), [Command Hub](../../docs/SOLSTICE_HUD.md), BattleWatch and [Strategic Map](../../docs/SOLSTICE_STRATEGIC_MAP.md). Keep local terrain, Wave, animation and metadata fixes. Preserve the original two-tick ranged timing.

1. **Animated models.** On a clean V18 presentation baseline only, run `python rts/tools/Solstice/setup.py "$packages"`. This uses the verified V11 and V18 ZIPs. Skip if already installed. See [PC setup](../../docs/SOLSTICE_UNITY.md).
2. **Cliffs, lava, combat, construction, destruction and recovery.** Use the cumulative Scars installer. It also includes cascades, light, terrain borders and battle damage. Earlier component packages are for comparison and recovery.
3. **Atmosphere, Living Battlefield, Immersion and Squads.** Apply one patch for the installed HUD version. The combined patch and Scars both make SimulationHost partial. Follow [the tested install sequence](Install.md) to skip exactly that duplicate edit.
4. **Maps.** Install Sunderstep from the prebuilt Handoff, then Hanging Cisterns **Resources revision 03**. The [compatibility patch](Cisterns-after-Scars.patch) adapts the Cisterns installer to the newer Scars shader. The older Cisterns and Aqueducts archives are historical. Keep the revised map and its matching mesh together. Map Kit contains concept grids and artwork, including Cinder Strait, for reference only.
5. **Audio and alerts.** Follow [the audio checklist](Audio.md). Wire one field host, use the approved Classic V2 alerts and disable overlapping legacy playback. Keep all replacement logic in presentation. Skip duplicated movement, order, combat and research audio.

## Review at 1×

Open `Solstice-Battlefield-Mixer.html` locally for the approved field mix. Use `Solstice-Battle-Themes.mp4` for score comparison and `Solstice-Sunderstep-Alerts-V2.mp4` for alert timing. These are in the releases directory. The Classic archive contains the Water vs Fire replay and its source scenario.

Before integrating into the main game, verify all three maps, both resource starts on Hanging Cisterns, fog of war, local-only notices, pause, seek and mute. Capture one normal-speed Water vs Fire session on Sunderstep with sound. The review movie uses reconstructed replay excerpts. Unity compilation, real device audio, visual checks and final gain tuning remain open.
