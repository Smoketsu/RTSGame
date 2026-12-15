<!-- rts/docs/reports/skirmish_cpu/safe_build/PREDECLARED.md: arms, seeds, commands and decision rule of the safe-pair experiment (CPU plan work item 2), committed before any evaluation game was run; never edited afterwards. -->
# Safe defence pairs: predeclared evaluation

Written and committed before the first evaluation game. Nothing below changes after a result is seen; no failed seed is dropped; no limit (4 sites, 3 builders), radius or other number of the candidate is tuned after the first evaluation game. A defect (crash, duplicate order, determinism break) is fixed, said so in the report, and then everything is re-run from the start on the same seeds.

## Arms (identical data, identical everything else)

| Arm | Profile | Role |
|---|---|---|
| control | `aggressive_s5` | historical control (income reference) |
| Standard | `aggressive_s5_rxdd` | the Standard difficulty; the arm the candidate must beat |
| candidate | `aggressive_s5_rxds` | `aggressive_s5_rxdd` plus `use_safe_defence_pairs` (hidden, experimental) |

Code under test: the commit that holds `rts/src/Ai/AiBrainSafeBuild.cs` and `rts/data/ai/aggressive_s5_rxds.json` (the parent of the commit that adds this file). Release build, `dotnet build rts/RtsGame.sln -c Release`, harness DLLs copied to a scratch folder outside the checkout and run from the repository root so every arm reads the same `rts/data`.

## Seeds

Base seed `B` = **4829371650284** (13 digits, picked before anything was run). Map `prototype_1v1`. Derived with `SeedDerivation.GameSeed(B, "prototype_1v1", <script stem>, g)`, g = 0 to 7 (games 0 to 11 for the ladder cells):

- Skai (`response_worker_raid_skai`): 2085115956973574010, 1311334181061824283, 4884740760494938437, 3771436716137323138, 18159821621263901050, 16807661203971471052, 10834443797602138815, 9421074124828239439
- Water (`response_worker_raid_water`): 9578519351106747218, 15751419759061011034, 15370593465323486278, 1065881242485250883, 6484545947925782292, 1124856476437276836, 15953097629952809679, 1852373835257458207
- Earth (`response_worker_raid_earth`): 11064548997950850945, 7365061057746976421, 6401067496020254043, 16334290992140401825, 3135791935860336391, 13951192672113441622, 18362029047250960837, 11326765442063903355
- Fire (`response_worker_raid_fire`): 12307549060767269061, 4663819522446375063, 510741637388289526, 2362862638872785280, 13771164066654286968, 10204568468545146750, 997005466503174710, 6223414216140104768

Freshness check (checker of the earlier reports, rewritten as `seedcheck.py`: spent numbers = every integer of 4 or more digits on any line mentioning "seed" under `rts/docs`, `rts/tools`, `rts/tests`, `rts/data/ai_eval.json` of this tree (27,146 numbers including the whole spent list of the task and the never-to-use 20261128, 20261219, 20261223) plus those of `origin/review/p013-water` (no report folder of that branch was pushed, so its own base seed could not be read; the branch holds no seed line that differs). Each was used as a base seed for games 0 to 71 of the four raid scripts and of all 16 matchups on `prototype_1v1` and `greybox_1v1`, and as a literal seed: 33,954,568 distinct seeds). Result for `B`: **0 collisions** of its 2,592 derived seeds (all distinct; games 0 to 71 of the 36 cells), `B` is not itself a spent number, and the 56 games of this run (32 raid games, 24 ladder games) are pairwise distinct. The other running builder's base seed (P-013 Water) is unknown to me; if it equals `B` that is its collision to resolve.

## Commands

All from the repository root, `--jobs 2` (shared 4-core machine). `H` = copy of the built harness, `O` = output folder outside the checkout.

1. Gate cells (6 cells: 3 arms x Skai, Water; the `raid_observation` member of every record gives completed coverage):

   `dotnet $H --data rts/data --response --profile <arm> --seeds 8 --seed 4829371650284 --jobs 2 --only response_worker_raid_<skai|water>.json --raid-observe --out $O/seeded/<arm>_<faction>.jsonl`

2. Builder deaths, idle time and income (48 single runs; metric definitions of the builder_safety report: "builders killed" = `worker_death` records whose order is a build order; "income in the minute after each wave" = `income_after` of the `wave` record, the 60 s after wave 1 and the 30 s that remain after wave 2; idle = the two wave windows added). Each run uses a data copy (symlinks, except the script file) whose script `seed` line holds the derived seed of that game:

   `dotnet $H --data $O/data/<faction>_<g> --response --profile <arm> --only response_worker_raid_<faction>.json --raid-trace $O/single/<arm>_<faction>_<g>.jsonl`

   Their RESPONSE lines must match the seeded runs (same pass/fail and worst-wave loss); a mismatch is reported.

3. Diagnostics, never gating: Earth and Fire raid scenarios, 3 arms x 2 factions x 8 seeds (`--only response_worker_raid_<earth|fire>.json`, same switches as 1); the counted 10-scenario suite for candidate and Standard (`--response --profile <arm>`, script seed 1234, no `--seeds`); a paired ladder of the candidate against Standard, 24 games with swapped starts:

   `dotnet $H --data rts/data --ladder --profile-a aggressive_s5_rxdd --profile-b aggressive_s5_rxds --games 12 --maps prototype_1v1 --matchups skai_vs_skai,water_vs_water --seed 4829371650284 --jobs 2 --out $O/ladder`

4. Per cell the number of DISTINCT final hashes among its 8 games is reported (the effective sample can be below 8).

## Decision rule (fixed)

Per faction, Skai and Water separately, candidate against the other arms on paired games (same derived seed, same game index):

- (a) both legacy raid checks (defence nearby; no more than 3 workers lost in the worst wave) pass in at least 6 of 8 games;
- (b) median common income in the minute after each wave of the candidate is at least 0.90 of the control `aggressive_s5` median on the matched seeds, for wave 1 and for wave 2 (ratio of the two medians over the 8 games, as the earlier gates computed it; the median of the 8 per-game ratios is also shown);
- (c) completed-coverage passes (`raid_observation` verdict `completed_coverage`) of the candidate are no fewer than Standard's;
- (d) total builder deaths over the 8 paired games are fewer than Standard's; where Standard has zero, the candidate must have zero.

PASS = (a) to (d) all hold on both factions. A PASS means only "run the second fresh set" (to be scheduled later, possibly on changed game data, both arms identical). Anything else is FAIL, or AMBIGUOUS when a bar is missed by one game or when fewer than 6 distinct final hashes make a cell's evidence thinner than 8 games; the candidate then stays experimental. Every regression seen (worker deaths, idle time, coverage, suite scenarios that flip, ladder) is reported whether or not it is in the rule.
