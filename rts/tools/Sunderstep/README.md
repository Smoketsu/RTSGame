# Sunderstep for the Unity session

Use the existing PC worktree with V18 installed. This branch is based on main at ac813b4. Bring across **only rts/tools/Sunderstep**. Keep the PC branch, its unpushed art, the corrected terrain reader, HUD, menus and timing changes. The package is self-contained and does not need the release art to generate the new canyon.

## Install on Windows

Close the Unity editor. From the root of the existing RTSGame-solstice checkout in PowerShell, use a spare directory for the tools. If any command fails, stop before continuing.

```powershell
git fetch origin review/sunderstep
$tools = Join-Path $env:TEMP ("Sunderstep-" + [guid]::NewGuid())
New-Item -ItemType Directory -Path $tools
git archive --format=zip -o "$tools/source.zip" FETCH_HEAD rts/tools/Sunderstep
Expand-Archive "$tools/source.zip" "$tools"
$kit = "$tools/rts/tools/Sunderstep"
python -m venv "$tools/env"
$py = "$tools/env/Scripts/python.exe"
& $py -m pip install numpy scipy
& $py "$kit/source/canyon.py"
& $py "$kit/install.py" "$PWD" --check
& $py "$kit/install.py" "$PWD"
```

Alternatively copy the prebuilt art/Sunderstep.bytes from Sunderstep-Flood-Unity.zip into the extracted kit's art directory and run install.py with system Python. The verified bake has SHA-256 `0ae8a7dd8c9b12128505acc952d84ee553a58f6b5f4130a21ad5484ce3e2632b`. NumPy 2.3.5 and SciPy 1.17.0 on Linux reproduced the file exactly. Other math libraries can change the texture slightly.

The installer edits only two statements in the existing reader. Review integration.diff if the guard has changed. Preserve the PC fix for interleaved faces. Avoid replacing the reader with an old V18 version. Reopen Unity, retain the generated resource metadata, and look for the painted canyon in Skirmish. Check for a mesh fallback warning. Refresh StreamingAssets/data before making a player build. Both peers need matching data.

The installer adds the map, seventeen scripts and a separate Sunderstep.bytes mesh. It patches two lines in SolsticeSurface.TryOpen. The existing Solstice map continues to load its own resource. No shader, unit designs, movement rules or attack timings change. The installer checks for local conflicts and stages the changes before writing. See integration.diff for the two reader edits. If you are only running the simulation, pass --data-only. That mode skips all artwork and C# edits. A clean first release upgrades in place. The installer recognizes the earlier map and mesh by checksum. Keep a copy of that release to roll back the map and mesh together.

## Where to look

The map is 96 × 96. Unity uses the south edge as row zero. The generator flips the original north-up layout once.

| Location | Focus X, Z | What to check |
| --- | --- | --- |
| Southwest start | 14.5, 15.5 | Home crystal access and the fork toward the red bench |
| Western ascent | 14, 36 | Formation width and slope alignment |
| Twin arches | 42, 64 | The arches stand on impassable rock, with a high road behind them |
| East end of the west bench | 55, 70 | A force can descend behind the fight at the Core |
| Dry wash | 48, 48 | The Core occupies a six-tile radius in the lowest ground |
| Northeast start | 81.5, 80.5 | The opposing start has a rotated copy of the same approach |

The new riverbed narrows at both ends and opens around the Core. A matched pair of sandstone shelves drops directly into the wash. Water can spill down the steep faces while ground units use the sloping approaches on either side. The wash uses layer 0, the home approaches use layer 1 and both benches use layer 2. Marked ramps link adjacent layers. Rock uses layers 4–7, separated from playable land by a minimum two-layer step. Heights, ramps and field positions have 180° symmetry. The landmark and dressing vary visually. The 14 common fields hold 3,000 each and the eight rare fields hold 600 each, matching the existing 1v1 supply. No new height bonus or environmental rule is assumed.

## Replays

Set SimulationHost to Script mode, seed override −1, continueAfterScript off and observer reveal on in the editor. Use the normal 55° camera at 1×.

- **scripts/sunderstep_spillway.json** runs a 36-second encounter. Follow the north ledge near (46, 55), then the wash near (48, 50). Two Tidepools and three Tidecallers supply Water. Fire enters from the southeast. The script sets the spawns, orders and three wave casts. The game resolves movement, attacks, flooding and evaporation.
- **scripts/sunderstep_patrol.json** follows six Earth Bruisers up the west ramp, across the bench and down the far side. The patrol has ordered waypoints. All six reached the far landing in the 50-second run.
- **scripts/sunderstep_wash.json** stages eight troops per side approaching the Core from the two ends of the wash. The simulation resolves the encounter. The scene runs for 27 seconds.
- **scripts/sunderstep_earth_fire.json** starts a full AI skirmish with headquarters and workers. The other eleven pairings reverse the spawns and cover all six faction matchups.

## South spillway comparison

For a direct comparison, use the same camera facing south at (49.5, 44.5). Each run lasts 50 seconds. Both start with the same roster, seed and positions. At tick 145 (7.25 s), only the Fire mortar orders differ. The three Water waves and the Fire melee orders are identical. No unit is removed by script.

| Script | Fire orders | Tidepools lost | Wet at end | Deep at end | Boiled drops |
| --- | --- | --- | --- | --- | --- |
| sunderstep_south_core.json | Contest the Core | 30.10 s | 315 | 0 | 2,217 |
| sunderstep_south_pools.json | Target both pools | 24.10 s and 39.75 s | 226 | 0 | 7,303 |

These counts come from V18 e629e8c. The south.csv file samples the whole low layer once a second and at each loss. The remaining water spreads after a source falls. The Grand Shell still supplies water elsewhere on the map. Targeting the pools also changes where Fire boils water, so the difference combines both effects. Neither match reaches victory. The ten mortars are a stress test for the shelf.

Record and verify all three scenarios from the checkout root after installation. Use a fresh destination folder. This uses the local .NET 8 BalanceHarness and ReplayCheck and saves the recordings and checkpoint logs outside the project.

```powershell
python "$kit/replays.py" "$PWD" "$tools/recordings"
```

| Script | Main ac813b4 | V18 e629e8c |
| --- | --- | --- |
| sunderstep_spillway | 4246d41cdc09b0f5 | cdd099fba12f80c1 |
| sunderstep_south_core | 4c972397187ddf9a | 81bf37eb90470258 |
| sunderstep_south_pools | 544f6e3b82b24c7b | dc923b6e2ee246f7 |

## Reading the north spillway film

The film opens with a 2.5-second view of the dry canyon. The fight runs continuously for 720 simulation ticks at 20 Hz with a 30 fps presentation. The two-tick delay on ranged attacks is unchanged. The upper-left timer is game time. The upper-right count covers all 446 tiles on the lowest layer. Wet includes deep. At least 128 drops on a tile qualifies as deep water.

| Game clock | Film clock | What to watch |
| --- | --- | --- |
| 2.55 s | 5.05 s | First wave travels east across the shelf |
| 6.80 s | 9.30 s | Second wave travels west. At 7 s, 2,223 drops spill over the cliffs in one update |
| 11.75 s | 14.25 s | Third wave heads south. At 12 s, 44 tiles are deep, the most in the encounter |
| 35.95 s | 38.45 s | The wash has 348 wet tiles, including 32 deep |

Fire boiled 2,687 drops across 21 events. The deep pool shrank as more sand got wet. Spread and evaporation both affect depth. The scripted encounter does not determine a winner or establish faction balance.

The file flood.csv contains one sample per simulation step. Water depth uses 256 drops per unit. The last two columns count transfers over drops of at least two layers and water boiled on that tick. A zero between flow updates means there was no new transfer recorded that tick.

The preview is an offline render using the game simulation, V18 assets and the baked mesh. The studio renderer draws cascades from recorded edge transfers and steam from boiling events. It eases the water front over 0.2 seconds. Lighting, audio, overlays and the preview effects belong to the film tools. The installer uses the project's existing Unity presentation. In Unity Play Mode, check for gaps at the curved lips, how the water shader follows the ramps, visibility behind the arches and performance with several active waterfalls. Play Mode has not been verified here.

## Headless results

Run from the checkout root after installation with .NET 8.

```sh
dotnet run -c Release --project rts/tools/BalanceHarness -- --data rts/data --script rts/data/scripts/sunderstep_spillway.json
```

On the V18 reference build e629e8c, the simulation's ground flow field reached the Core from all 4,838 playable tiles, including all 22 resource locations. No rock tile was reachable. The dry wash covers 446 tiles, 4.84% of the map. The five-minute runs used aggressive_s5 on both sides, seed 7614 and 6,000 ticks at 20 Hz. Every pairing had combat. The first attacks occurred between 101.10 and 148.15 seconds. All twelve runs reached the cutoff without a winner. The instrumented reruns reproduced the final state hashes from the regular harness. See skirmishes.csv for individual results. Shot counts include melee attack events. Entity counts include buildings.

The spillway script finished without rejected commands. Its BalanceHarness hash was cdd099fba12f80c1. The separate review host omits the harness controllers and produced D6C317609A89FFB1 with and without the renderer. Both review runs gave identical unit positions, event streams, water transfers and tile depths.

## Source

The portable terrain generator uses Python, NumPy and SciPy. Optionally pass --native to canyon.py on Linux with g++ for faster shadows. Run source/scenarios.py only to regenerate the JSON files. For a headless checkout, run `python rts/tools/Sunderstep/install.py . --data-only` without generating art.

The spillway recording passed ReplayCheck at every checkpoint on each corresponding build. Main ac813b4 ends at 4246d41cdc09b0f5. V18 e629e8c ends at cdd099fba12f80c1. The two builds have different flood rules. Record a fresh replay on the local PC branch and compare against that same checkout.

```powershell
dotnet run -c Release --project rts/tools/BalanceHarness -- --data rts/data --script rts/data/scripts/sunderstep_spillway.json --record "$tools/spillway.rtsreplay"
dotnet run -c Release --project rts/tools/ReplayCheck -- --data rts/data --replay "$tools/spillway.rtsreplay"
```
