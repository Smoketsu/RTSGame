<!-- rts/docs/SOLSTICE_UNITY.md -->
# Solstice V18 implementation plan for the Unity session

Use this in place of the V16 archive directions for work item 3. The review branch holds candidate simulation and timing changes. Presentation source, models, material palettes and baked terrain come from the two local releases. The PC session owns editor integration. The headless session owns the controlled gameplay comparisons.

## 1. Assemble the local worktree

Read CLAUDE.md, rts/src/Game/CLAUDE.md and the current HANDOFF_UNITY.md on main. Keep any pending scene edits in their original checkout. Obtain the original RTSGame-Unity-V11.zip and Solstice-Unity-V18.zip from the project owner. Leave both in Downloads with the original names. No V16 archive is needed.

From the Git root with Unity closed, run the following once with Python 3.10 or newer. Use a new worktree name if this one already exists.

```powershell
git fetch origin main review/art-v18
git worktree add -b pc/solstice-v18 ../RTSGame-solstice origin/review/art-v18
cd ../RTSGame-solstice
python rts/tools/Solstice/setup.py
git status --short
```

Pass the directory containing both releases as the optional argument to setup.py. The script checks both SHA-256 digests, applies only Game changes in a temporary staging directory and merges 122 Unity files in order. Existing metadata is preserved. It makes no commits. The local worktree should show asset changes after setup. Do not apply the full archive patches again. Keep any local art separate from public code changes.

## 2. Establish controls and isolate gameplay

The integration base is f99c2cb. Compare these variants on the same scripts, Standard profiles and seeds. Preserve the original controls and identify the code and content digest in each report.

| Variant | Revision | Check |
| --- | --- | --- |
| Control | f99c2cb | Record the four smoke scripts and original timings |
| Timing only | 5155639 | Check the 18 unit edits and ElementalTiming.csv against actual impact ticks |
| Terrain only | Apply b4bbce1 on a disposable control checkout | Check cliff transfers, raised ground routing, ownership and evaporation |
| Combined | review/art-v18 with local setup | Compare harness, Unity and replay hashes within the same version |

Run the .NET 8 build and tests from the Git root. Record failures before changing any expected hash. Compare first kill, dead-target shots, trades, worker losses, predictor eligibility and paired wins. If restoring the original timings, adjust the windup, flight and visual checks together. Keep both gameplay changes off main pending review.

```powershell
dotnet restore rts/RtsGame.sln
dotnet build rts/RtsGame.sln -c Release --no-restore
dotnet test rts/RtsGame.sln -c Release --no-build
```

## 3. Import and finish the presentation

1. Open rts/src/Game in Unity 6000.6.7f1. Resolve compile and shader issues first. Check importer changes and retain existing GUIDs.
2. Run RTS → Import Four Faction Pack, RTS → Check V18 Motion and RTS → Check V11 Projectiles. Motion invokes Check cliff flow. Verify 63 models, 202 clips, nine stationary lava pools, 18 ranged profiles and 33 destruction plans.
3. Inspect all factions at the 55° in-game camera and 1× speed. Check thin rings, melee contact and recovery, the Lancer's grip and the Brinecaster's rotating shell. Its underside should release after five ticks of lift, followed by five ticks of travel.
4. Drive the Tidecaller support animation from a visible WaveCastEvent. Add no simulated shot or duplicate water. Check fog, movement interrupts, death during a queued shot, pause and replay.
5. Pause for three real seconds during gathering, placement, a shot, steam and building collapse. Compare identical ticks at 0.5×, 1× and 2×. Test repair, unfinished buildings, uprooting, hidden destruction, persistent ruins, rebuilding, reclamation and restart. Ensure decorative remains cannot obstruct movement or leak vision.

## 4. Reproduce Fire versus Water and Earth diversion

On prototype_1v1, use the setup in V18 Review/siege18.py. Place the Grand Shell at (80.5, 77.5), Tidepools at (82.5, 75.5) and (85.5, 75.5), and two Coral Turrets. Allow six seconds of flooding, approach from the east, attack the sources and then the HQ. Issue a legal Wave while the Tidecaller is alive. Capture one real match and its replay. The offline timing references are 14.70 and 20.40 seconds for pool losses, 24.90 for Wave and 53.35 for HQ collapse. Live results may differ.

Count input, evaporation, recession and explicitly displaced losses separately. A shallow direct hit dries the tile. A deep hit leaves 64 drops at default tuning. A source hit can remove up to 64 drops per wet, unblocked cardinal neighbor at matching elevation. Verify the shot-tick depth change and impact-time steam. Move the proposed shoreline cap to validated tuning before promotion. Test refilling and capacity loss independently.

Raise the Guardian's 3 × 3 patch at (83, 74) for 30 simulation seconds. Check the blocked lip, both outlets and reopening. Cover walls, ramps, full basins, enemy water, no-flood areas, tie ordering and zero surviving sources. Add NUnit cases and complete determinism review.

## 5. Report back

Return the editor version, exact revisions, console results, import counts, smoke hashes, 1× footage, replay comparison and crowded-fight frame times and allocations. Refresh player data following the current Unity build procedure. Check the desktop player before promotion.

Offline checks passed for the release assembly, projectile atlas, geometry, destruction, two staged sieges and flood conservation. Unity compilation, Play Mode, player builds, .NET tests and live replay parity remain unverified.
