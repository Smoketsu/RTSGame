# Solstice PC handoff for Unity

**Start with the current PC worktree.** Keep its local terrain reader, art, metadata, animations and scene fixes. This review branch brings together the V18 presentation code and the Sunderstep source kit. It does not install content into a running project.

## What is here

| Item | Status and next action |
| --- | --- |
| [Menus](../../docs/SOLSTICE_MENUS.md), [Command Hub](../../docs/SOLSTICE_HUD.md) and [battlefield through Strategic Map](../../docs/SOLSTICE_STRATEGIC_MAP.md) | Inherited from `review/solstice-battlefield-v18` at `e629e8c`. Compare against the PC checkout before applying anything. Skip patches for features already there. |
| [Sunderstep](../Sunderstep/README.md) | All 32 tracked files from `review/sunderstep` at `4909483`. Includes map JSON, installer, 17 scenarios, source for the terrain bake and run records. Available now. |
| [Audio samples](Samples/) | Two original WAVs for reference only. The complete 512-file bank and five Classic alerts require the two ZIPs rebuilt from the repository packages below. |
| Hanging Cisterns, revised opening | Rebuild the verified ZIP from the repository packages below. Earlier Cisterns and optional presentation releases remain external; see the [inventory](packages.json). |

## Get the tools without changing branches

Run from the PC checkout with PowerShell. This exports just the two tool directories into a fresh temporary directory.

```powershell
git fetch origin review/solstice-unity-handoff
if ($LASTEXITCODE -ne 0) { throw "Fetch failed" }
$drop = Join-Path $env:TEMP ("Solstice-" + [guid]::NewGuid())
New-Item -ItemType Directory -Path $drop | Out-Null
git archive --format=zip -o "$drop/tools.zip" FETCH_HEAD rts/tools/Sunderstep rts/tools/SolsticeHandoff
if ($LASTEXITCODE -ne 0) { throw "Export failed" }
Expand-Archive "$drop/tools.zip" $drop
$kit = "$drop/rts/tools/Sunderstep"
$handoff = "$drop/rts/tools/SolsticeHandoff"
```

1. **Sunderstep.** Follow the [bake and install instructions](../Sunderstep/README.md) using the exported `$kit`. Generate the canyon with `source/canyon.py` or use the matching prebuilt mesh. Run `python "$kit/install.py" "$PWD" --check` before installing with Unity closed. Keep the corrected interleaved face reader. Verify both maps load, then refresh StreamingAssets/data for a player build. The original Solstice map must still work.
2. **Hanging Cisterns.** Start with `Hanging-Cisterns-Resources-Unity.zip` for the revised opening. It includes the revised bake and Aqueducts changes. Follow its installer guide. Avoid overwriting revised resources with an older map. Confirm both spawns can gather at match start. Keep AI and balance changes in their own workstream.
3. **Presentation.** For a fresh V18 checkout use [the PC setup guide](../../docs/SOLSTICE_UNITY.md) for V11/V18. Check local terrain, cliff and waterfall fixes first. Inspect the Map Kit, Squads and Immersion release guides against the local install. Use the appropriate incremental patch when available. The inventory includes older component releases for recovery. Do not apply all of them in sequence.
4. **Audio.** Use `Solstice-Battlefield-Audio-Unity.zip` and `Solstice-Classic-Alerts-Unity-V2.zip`. Classic V2 supersedes the first alerts and the advisor variant. Follow the [audio checklist](Audio.md).

### Rebuild the implementation ZIPs from Git

With Python 3.11+, run these commands after exporting the two tool folders above. The helper joins the parts and verifies SHA-256 before making the original packages available. No Git LFS or Library download is needed for these packages.

```powershell
$packages = Join-Path $drop "packages"
python "$handoff/reassemble.py" "$packages"
if ($LASTEXITCODE -ne 0) { throw "Package verification failed" }
```

The output includes the battlefield audio bank, Classic V2 alerts, revised Hanging Cisterns and the cumulative Scars release with its earlier terrain and combat passes. Use Scars for V18 terrain, including the cliff, cascade, destruction and recovery updates. Keep earlier passes for comparison. Optional historical releases still come from the package inventory.

### Optional staging check

Use a fresh output folder outside the project.

```powershell
python "$handoff/stage.py" "$packages" "$drop/releases"
```

This helper only reads files named in the catalog. It checks sizes, unpacks supplied archives into separate directories, validates every available audio package against its SHA-256 manifest and writes a list of absent files, including optional releases. It never downloads, installs, applies patches or runs archive contents. Use trusted copies of the project releases. The staging helper has not been run in the Unity environment.

## Return for review

Capture Water vs Fire on Sunderstep at 1× from Water's perspective. Include a quiet build, research, combat transition, structure loss and the critical HQ warning. Check the warnings on live play as well as replay. Report double cues, missed warnings, hidden information or a mismatched map before changing any music or balance.
