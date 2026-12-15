# RTSGame implementation plan for Claude

**Goal** — Build a credible Standard skirmish opponent and integrate the four-faction visuals without losing the ability to explain balance changes.

**Baseline** — [Smoketsu/RTSGame at cadf194](https://github.com/Smoketsu/RTSGame/tree/cadf194f6bcd040cc817400e5aa1af4fae05ea4e/rts), 14 December 2026. All paths below start at the repository root. Compare HEAD to this revision first. Keep later fixes, existing user changes and applicable project instructions. Treat finished tasks as verification work.

## Start here

> Claude, implement PR 1 first. Read the existing skirmish CPU plan and builder-safety results. Add observation and regression tests, reproduce the existing controls, and report the results before altering any decisions. Continue with PR 2 on the original timing table. Keep each subsequent experiment independently reversible. If Unity or the asset archives are unavailable, continue the headless CPU work and explicitly list the outstanding integration tests.

**Keep Standard on `aggressive_s5_rxdd`.** Preserve the older `aggressive_s5` as a historical control and `aggressive_s5_rxdb` as a diagnostic comparison. Leave stats, Momentum, map rules, flood propagation and difficulty bonuses unchanged during CPU experiments. Keep unproven candidates opt-in. A failed candidate should leave the existing default intact.

| Work item | Depends on | Output |
|---|---|---|
| 1. Measure real raid recovery | Current main | Reproducible control and stronger diagnostics |
| 2. Find a safe way to build | 1 | One candidate profile and paired results |
| 3. Integrate V11 and V16 | Original main plus archives | Reviewable Unity build and isolated timing experiment |
| 4. Make Water use Wave | 1 for AI, 3 for model playback | Separate CPU and presentation changes |
| 5. Test pursuit and retreat | 1 | Decision telemetry, then one supported change |
| 6. Validate the release candidate | Selected changes above | Matched regression runs and human playtest report |

PR 3 can run alongside the CPU work. Use the same combat data for both sides of each AI comparison. Recheck accepted changes together in step 6.

## 1 • Establish the control and fix what the test measures

Read `rts/docs/reports/skirmish_cpu/{PLAN.md,builder_safety/README.md,depot_defence/README.md}`. The published 46/48 versus 8/48 counts are scripted Skai and Water raid passes. They do not measure match wins. On the third set, Standard lost 38 Skai workers and the refusal candidate lost 14, yet passes fell from 8/8 to 4/8. The original defense check accepts an unfinished foundation near the depot closest to the spawn point at 330 seconds.

**Reproduce before editing.** Run from the repository root on the supported .NET SDK. Record the commit, SDK, exact data version, commands and output directory outside the checkout. The following PowerShell example uses the published third seed set only for regression.

```powershell
dotnet build rts/RtsGame.sln -c Release
if ($LASTEXITCODE -ne 0) { throw "Baseline build failed" }
dotnet test rts/tests/Sim.Tests -c Release
if ($LASTEXITCODE -ne 0) { Write-Warning "Document baseline test failures" }
$results = Join-Path ([IO.Path]::GetTempPath()) ("rts-control-" + [guid]::NewGuid())
New-Item -ItemType Directory -Path $results | Out-Null
foreach ($profile in @("aggressive_s5","aggressive_s5_rxdd","aggressive_s5_rxdb")) {
  foreach ($faction in @("skai","water")) {
    $out = Join-Path $results "$profile-$faction.json"
    dotnet run --project rts/tools/BalanceHarness/Rts.Tools.BalanceHarness.csproj -c Release --no-build -- --data rts/data --response --profile $profile --seeds 8 --seed 3951846027715 --jobs 3 --only "response_worker_raid_$faction.json" --out $out
    $code = $LASTEXITCODE
    if ($code -notin @(0,2)) { throw "Harness error for $profile $faction" }
    if ($code -eq 2) { Write-Warning "Scenario failures recorded for $profile $faction" }
    if (-not (Test-Path -LiteralPath $out)) { throw "Missing results $out" }
  }
}
```

Compare against the published third-set pass counts in profile order, Skai 1/8, 8/8, 4/8 and Water 1/8, 8/8, 7/8. Investigate differences before claiming improvement. For per-game evidence use the report’s single-run `--raid-trace` procedure with derived seeds on data copies. Verify response lines match the batch.

**Implementation** — Extend `rts/tools/BalanceHarness/ResponseChecks.cs`, the response sampler and `RaidTrace.cs`. Keep the legacy check and its output stable. Add separate opt-in observations keyed by wave, original threatened depot ID and timestamp. Resolve the depot from the threatened workers’ assigned drop-off at first exposure. Log ambiguity or no assignment explicitly. Keep the same ID if it dies. Never credit a later replacement for protecting a destroyed base.

- Record the first foundation, completion, first eligible target and first defensive shot. Count completed defenses covering the threatened approach. Mark absent opportunities as unavailable, never as zero-delay successes.
- Track workers exposed, killed, building, evacuated and idle, plus time to first resumed deposit and total common income in the minute after each wave. Preserve existing metric windows for historical comparisons.
- Add fixtures for an unfinished tower, a completed tower with no possible shot, a lost depot, two simultaneous raids and a feint followed by a switch. Derive Earth and Fire scenarios from the existing Skai and Water scripts in `rts/data/scripts/ai_eval/`. Verify faction-specific IDs, legal spawns and comparable exposure before counting them.

**Done when** — Old check outputs and simulation hashes agree with observation disabled and enabled. The unfinished tower passes the historical proximity test and fails completed coverage. Archive the paired rows and identify whether time was lost before issuing an order, during travel, during construction or after evacuation.

## 2 • Save builders while maintaining defense

In `rts/src/Ai/AiBrain.cs`, inspect `TryBuild`, `PickBuilder`, the raided-depot exception and retry bookkeeping. See `AiBrainPlacement.cs` for legal sites and `AiProfile.cs` for switches. The current safety experiment refuses a single builder/site pair. Start with a narrow candidate for a raided depot without coverage.

1. Try the original preferred site and builder. If exposed, examine other free builders for that site, then alternate legal sites that still cover the original approach. Start with at most three builders and four sites. Use existing visibility and path-exposure estimates. Do not access hidden units.
2. Reject unsafe pairs. Rank the rest by adequate coverage, travel cost and stable tile and unit IDs. Reuse legal-placement, reservation, cost and command-limit checks. Never issue multiple orders for one defense.
3. If none qualify, retain demand for that depot and reconsider on the next think. Clear demand on coverage, depot loss or expired threat. Avoid reserving a worker or starving unrelated production while waiting. Prefer recomputing from current state. Include any added persistent decision state in the project’s deterministic state handling.
4. Test a blocked nearest builder, exposed preferred tile, all sites unsafe, scout departure, simultaneous depots, loss of funds and duplicate orders. Keep the new switch off by default. Compare candidate to Standard with identical data elsewhere.

**Decision rule** — For each faction require the existing 6/8 both-check minimum and median income at least 90% of the historical control after each wave. Also require completed coverage no worse than Standard and fewer total builder deaths across paired games. Report per-faction losses, idle time and every regression. Repeat on a second fresh set. If builder deaths are already zero, require zero. A pass warrants playtesting. Keep a failing or ambiguous candidate experimental.

Use `SeedDerivation.GameSeed` in `rts/tools/BalanceHarness/SeedDerivation.cs` to check actual game seeds against prior runs and each other. Commit the proposed seeds and criteria before evaluating. Never discard failed seeds. Confirm ordinary matches with swapped starts and side assignments.

## 3 • Integrate the art and isolate the timing decision

**Inputs for a clean checkout** — Supply `RTSGame-Unity-V11.zip` and `Solstice-Unity-V16.zip` outside the repository. V16 includes the earlier terrain, gathering and construction upgrades. If a newer version is present, inspect its upgrade guide first. Never stack multiple cumulative patches.

1. In a clean integration branch, run `git apply --check` then `git apply` on V11’s `Playback.patch`. Merge V11 Assets into `rts/src/Game/Assets`, retaining Unity metadata. Next check and apply V16’s `V11-to-V16.patch`, then merge V16 Assets. For an already upgraded checkout use the single applicable row in V16’s README. Keep Studio, Review, archives and generated caches outside Assets.
2. Split out the 18 unit JSON changes and their dependent visual timing configuration for review. The original table uses two ticks. The full upgrade uses four to ten at 20 Hz. Brinecaster goes from 100 ms to 500 ms including windup. `CombatSystem.cs` schedules real damage from that value. Treat the full upgrade as a candidate until approved.
3. For a visual-only build on old rules, derive launch and flight from the original hit deadline. Shorten the windup and flight together, including the special Brinecaster branch. Make the projectile table, runtime effects and editor check agree with the chosen table. Do not merely revert the JSON or suppress checks. If the effect cannot fit, keep it experimental.
4. Compare the two tables on identical Standard profiles and seeds. Measure first kill, simultaneous deaths, queued damage against dead targets, worker losses, ten-second army trades and paired wins. Inspect `data/scripts/fights/predict.json` under rts and log eligible fight counts by mechanic. The evaluator treats delays over two ticks differently. Preserve the prior results as a separate baseline.
5. Review `P003CombatTests`, `MissingRosterTests`, `HeldOutTests`, `HarnessUnitTests`, `HarnessBatchTests` and determinism fixtures. Preserve schema rejection tests. Replace brittle literal edits with explicit fixtures where practical. Update expected timings and hashes only after explaining the differences and choosing a table. Refresh player data and compare its hash with harness inputs.

**Unity verification** — Run RTS → Import Four Faction Pack, Check V16 Motion and Check V11 Projectiles. Expect 63 models, 202 clips, nine fixed pools, 33 destruction plans and 18 ranged profiles. The earlier 198-clip total predates four placement takes. Verify actual imported counts. Capture one real Prototype 1v1 match and replay.

- In `SimulationHost.cs`, `ClipPlayer.cs`, `EventView.cs` and the V16 views, synchronize clip position, blending, contact offsets and corpse lifetime to simulation time plus interpolation. Pause without waiting for another tick. Preserve V16’s limited final collapse after victory. Do not advance long-term terrain recovery during pause.
- Pause for three wall-clock seconds midway through gathering, placing, launching and dying. Repeat at 0.5×, 1× and 2×. Compare matching ticks. Test an interrupted gather, an uprooted HQ, a moving turn after firing and death during a turn. Watch pools in world space.
- Test a canceled structure, unfinished structure killed in combat, hidden destruction, visible rebuild on the same center, restart and final HQ collapse. Ruins must not reveal hidden events or change pathing. Profile a crowded fight on the intended target device and record frame times and allocations against the old build.

## 4 • Give Water a complete ability path

**Presentation** — In the host’s event handling use `WaveCastEvent` from `rts/src/Sim/Events/FloodEvents.cs`. Resolve the visible caster and cast direction. Trigger the existing Tidecaller support take once, preserve the HUD effect, and avoid creating a simulated shot or adding extra flood. Test player, CPU and replay casts, hidden casts, invalid orders and caster death.

**CPU** — Standard disables support production and generic casts. Inspect `AiProfile.cs`, `AiBrain.cs`, `AiBrainAbilities.cs` and the existing support experiment. Use a Water-only test seat so enabling generic switches cannot change the opponent. First test one reachable Tidecaller with an escort and a fallback when rare resources are short. Then test valid Wave targeting. Compare each step against the prior one and Standard. Keep anti-air composition changes separate.

**Done when** — The CPU trains a caster, reaches a contested fight, uses Wave against a valid group, avoids empty lanes and resumes production when blocked. Test dry and water-rich conditions with identical terrain rules across comparison arms. Record opportunities, casts, flooded damage, ten-second survival, economy and wins. Reject increased casting paired with worse trades. Keep downhill flood changes on a separate versioned map/rules comparison.

## 5 • Improve fight selection only where measured

In `AiBrainFight.cs`, log current predictions beside a passive estimate based on nearby combatants, reachable reinforcements and visible defenses. Compare against army value lost by each side over the next ten seconds. Record retreat reversals, tower exposure, flood coverage and favorable opportunities skipped. Use existing information available to the CPU.

Run tower bait, open-ground feints, delayed reinforcements and a switch from air to ground. If a consistent error appears, change one factor behind a switch. Compare paired outcomes and repeat on held-out seeds. Reject a policy that simply avoids combat. Defer new difficulty levels and stat changes until these tests establish a trustworthy Standard opponent.

## 6 • Release decision and handoff

Run the full simulation tests, repeated replay hashes, four-faction raid checks and paired matchups with both starting positions. Run eight diagnostic human games, two against each faction. In one game pressure a depot twice and switch bases. In the other bait a pursuit and counterattack. Use the same map and profile. Hide experimental profiles behind a developer control for public tests. Record where the opponent first became predictable. Do not infer overall win rates from eight games.

For each PR include a short report under `rts/docs/reports/skirmish_cpu/` with commit, profiles, data hash, derived seeds, maps, commands, paired outcomes, failed cases, unrun tests and rollback instructions. Separate results measured in Unity from harness runs and offline renders. Keep the old default and timing table available until the selected combination passes. Request a balance decision if results conflict. Do not silently relax thresholds.

**Planning verification** — Both clean-install patches applied in sequence to a disposable export of the reviewed source. V16’s offline assault script ran successfully. These checks do not establish Unity compilation, live gameplay behavior or CPU performance. The new experiments and release criteria above are proposed work.
