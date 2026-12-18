# Tested PC installation order

Use the variables from [the export step](README.md). Run from the existing PC project root. These commands modify the working copy, so close Unity, save local changes and skip features that are already installed. They target the V18 baseline with the animated model setup complete. If a check fails, keep local edits and inspect the reported file before proceeding.

## 1. Cumulative terrain

```powershell
$scars = "$releases/Solstice-Scars-Unity/Solstice-Scars"
python "$scars/install.py" "$PWD" --check
if ($LASTEXITCODE -ne 0) { throw "Review terrain changes before installing" }
python "$scars/install.py" "$PWD"
if ($LASTEXITCODE -ne 0) { throw "Terrain installation failed" }
```

Apply Scars before the combined Squads patch on a fresh baseline. Both packages change the same SimulationHost declaration. If Squads is already installed and terrain is missing, compare the two changes in a clean worktree and retain the partial declaration. Avoid reinstalling older standalone terrain updates.

## 2. Squad motion and atmosphere

For the Strategic Map baseline with Scars installed, the only change in the combined patch's SimulationHost hunk is already present. The following check confirms the partial declaration before excluding that file. Other patch failures still stop the install.

```powershell
$squads = "$releases/Solstice-Squads-Unity"
$patch = "$squads/After-Strategic-Map.patch"
$hostFile = "rts/src/Game/Assets/Scripts/Bootstrap/SimulationHost.cs"
if (-not (Select-String -Path $hostFile -SimpleMatch "sealed partial class SimulationHost : MonoBehaviour" -Quiet)) {
    throw "Check the Scars installation and SimulationHost declaration first"
}
git apply --check "--exclude=$hostFile" "$patch"
if ($LASTEXITCODE -ne 0) { throw "Review existing presentation patches" }
git apply "--exclude=$hostFile" "$patch"
if ($LASTEXITCODE -ne 0) { throw "Squad patch failed" }
```

If Immersion is already installed, use the Squads README and its `After-Immersion.patch` instead. If Unity reports CS0104 for EntityId in HarvestView.cs, check the included optional alias patch. Preserve existing local fixes.

## 3. Prebuilt Sunderstep

```powershell
$sun = "$releases/Sunderstep-Handoff/Sunderstep"
python "$sun/install.py" "$PWD" --check
if ($LASTEXITCODE -ne 0) { throw "Review Sunderstep reader changes" }
python "$sun/install.py" "$PWD"
if ($LASTEXITCODE -ne 0) { throw "Sunderstep installation failed" }
```

Install Sunderstep first. Its original installer expects a single-map or two-map reader. Keep the interleaved face fix and original Solstice resource. The [source kit](../Sunderstep/README.md) is available if you need to rebuild the mesh.

## 4. Hanging Cisterns with the revised opening

The Scars shader computes UVs using world position and a grid offset. The stock Cisterns installer expects the older UV expression. Apply the small patch once to the extracted installer. It preserves the Scars calculation and adds altitude for the ornamental falls and mist. The original ZIP stays intact.

```powershell
$cis = "$releases/Hanging-Cisterns-Resources-Unity/Cisterns"
$fix = "$handoff/Cisterns-after-Scars.patch"
git -C "$cis" apply --check "$fix"
if ($LASTEXITCODE -ne 0) { throw "Use a freshly staged Cisterns revision 03 folder" }
git -C "$cis" apply "$fix"
if ($LASTEXITCODE -ne 0) { throw "Cisterns installer patch failed" }
python "$cis/install.py" "$PWD" --check
if ($LASTEXITCODE -ne 0) { throw "Review Cisterns shader or map conflicts" }
python "$cis/install.py" "$PWD"
if ($LASTEXITCODE -ne 0) { throw "Cisterns installation failed" }
```

Retain all generated Unity metadata. Refresh the player build's StreamingAssets data and keep both peers on matching data. Continue with [the audio checklist](Audio.md).

## Checks completed outside Unity

The V11/V18 setup installed 121 files in a disposable checkout of the relevant V18 paths. The Scars installer, cumulative squad patch with the duplicate declaration excluded, and both prebuilt map installers applied successfully. A second Cisterns check reported an existing install. The final reader selects a distinct mesh for each map and selects the water shader only for Hanging Cisterns.

| Map | Vertices | Triangles |
| --- | ---: | ---: |
| Sunderstep | 281,913 | 357,104 |
| Hanging Cisterns revision 03 | 217,878 | 215,448 |

These checks cover source and asset installation. Compile in Unity, check the shader and map selection in Skirmish, and test the audio under combat load before merging.
