<!-- rts/docs/SOLSTICE_UNITY.md -->
# Solstice V18 implementation plan for the Unity session

Use this in place of the V16 archive directions for work item 3. The review branch keeps the original two-tick ranged delays and the candidate terrain rules. Presentation source, models, material palettes and baked terrain come from the two local releases. The PC session owns editor integration. The headless session owns the controlled gameplay comparisons.

## Update the existing PC worktree · 15 Dec 2026

The longer shot delay experiment is retired. Keep the imported art, Wave event, local compile fixes, siege scripts and vertical walls. Close Unity, save local work and run the following from the root of the existing pc/solstice-v18 worktree. Its previous upstream was 19401aa.

```powershell
git fetch origin review/art-v18
git merge --no-edit origin/review/art-v18
python rts/tools/Solstice/setup.py --timing-only
git diff --stat
```

The merge restores the 18 unit files and the timing CSV. The last command that runs Python applies a small local presentation patch with context checks. It can be run again safely. If Git reports a conflict, retain PC-specific changes and reconcile only the shot edits. Do not reinstall the ZIPs. For a new worktree follow section 1 instead.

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

Pass the directory containing both releases as the optional argument to setup.py. The script checks both SHA-256 digests, applies only Game changes in a temporary staging directory and merges the Unity files in order, keeps the tracked timing table and applies the shell timing patch. Existing metadata is preserved. It makes no commits. The local worktree should show asset changes after setup. Do not apply the full archive patches again. Keep any local art separate from public code changes.

## 2. Verify the original timing

All 18 ranged attacks land two simulation ticks after firing (100 ms at 20 Hz). Most launch immediately. The Brinecaster reaches its authored release pose on tick one, then the shot travels for one tick. Cooldowns, damage and melee timing are unchanged. The presentation samples the shell from the interpolated simulation clock.

Compare against main for unit definitions. Run the .NET 8 suite and the four smoke scripts. Check Loader_HitDelayTicks, projectile impact events, both local V18 scenarios and same-version replay hashes. Record results before editing any pins. The terrain changes remain independent and can still affect flood tests. The long-delay previews and their hashes are historical only. Re-record siege and diversion from the original command scripts and refresh the player data before rebuilding. Keep the old build for old recordings.

```powershell
dotnet restore rts/RtsGame.sln
dotnet build rts/RtsGame.sln -c Release --no-restore
dotnet test rts/RtsGame.sln -c Release --no-build
```

## 3. Import and finish the presentation

1. Open rts/src/Game in Unity 6000.6.7f1. Resolve compile and shader issues first. Check importer changes and retain existing GUIDs.
2. Run RTS → Import Four Faction Pack, RTS → Check V18 Motion and RTS → Check V11 Projectiles. Motion invokes Check cliff flow. Verify 63 models, 202 clips, nine stationary lava pools, 18 ranged profiles and 33 destruction plans.
3. Inspect all factions at the 55° in-game camera and 1× speed. Check thin rings, melee contact and recovery, the Lancer's grip and the Brinecaster's rotating shell. Check one tick of lift and one of flight. The underside should be aligned at release, with damage and impact together on tick two.
4. Drive the Tidecaller support animation from a visible WaveCastEvent. Add no simulated shot or duplicate water. Check fog, movement interrupts, death during a queued shot, pause and replay.
5. Pause for three real seconds during gathering, placement, a shot, steam and building collapse. Compare identical ticks at 0.5×, 1× and 2×. Test repair, unfinished buildings, uprooting, hidden destruction, persistent ruins, rebuilding, reclamation and restart. Ensure decorative remains cannot obstruct movement or leak vision.

## 4. Reproduce Fire versus Water and Earth diversion

On prototype_1v1, use the setup in V18 Review/siege18.py. Place the Grand Shell at (80.5, 77.5), Tidepools at (82.5, 75.5) and (85.5, 75.5), and two Coral Turrets. Allow six seconds of flooding, approach from the east, attack the sources and then the HQ. Issue a legal Wave while the Tidecaller is alive. Capture one real match and its replay. The offline timing references are 14.70 and 20.40 seconds for pool losses, 24.90 for Wave and 53.35 for HQ collapse. Live results may differ.

Count input, evaporation, recession and explicitly displaced losses separately. A shallow direct hit dries the tile. A deep hit leaves 64 drops at default tuning. A source hit can remove up to 64 drops per wet, unblocked cardinal neighbor at matching elevation. Verify the shot-tick depth change and impact-time steam. Move the proposed shoreline cap to validated tuning before promotion. Test refilling and capacity loss independently.

Raise the Guardian's 3 × 3 patch at (83, 74) for 30 simulation seconds. Check the blocked lip, both outlets and reopening. Cover walls, ramps, full basins, enemy water, no-flood areas, tie ordering and zero surviving sources. Add NUnit cases and complete determinism review.

## 5. Report back

Return the editor version, exact revisions, console results, import counts, smoke hashes, 1× footage, replay comparison and crowded-fight frame times and allocations. Refresh player data following the current Unity build procedure. Check the desktop player before promotion.

Offline checks passed for the release assembly, projectile atlas, geometry, destruction, two staged sieges and flood conservation. Unity compilation, Play Mode, player builds, .NET tests and live replay parity remain unverified.
