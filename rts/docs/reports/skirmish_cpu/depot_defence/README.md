<!-- rts/docs/reports/skirmish_cpu/depot_defence/README.md: experiment of skirmish CPU plan step 3, third bullet ("A second tower after losses"): rule SD exempts a raided drop-off that has no defence from the value cap (switch use_raided_depot_defence); candidates aggressive_s5_dd and aggressive_s5_rxdd, trace, gate on fresh seeds, side effects. -->
# A tower for a raided depot that has none: the value-cap exception of rule SD

[Plan, step 3 (third bullet)](../PLAN.md) · [Evidence: raid_exposure_2, part B](../raid_exposure_2/README.md) · Branch `review/depot-defence` · Nothing was tuned after seeing results. The two arms, the gate bars and the seeds were fixed before the first run. Nulls are reported as nulls.

## Result in one paragraph

The exception does what part B said it would. With `use_raided_depot_defence` on, a raided drop-off that has no own static defence near it is no longer held by the value cap, and a raided drop-off that has one and fails the cap no longer ends the loop for the drop-offs behind it. On 8 fresh seeds per faction (Skai, Water), the step 2 gate (both raid checks on at least 6 of 8, median income in the minute after each wave at least 90% of the unchanged CPU's) gives:

| Arm | Skai: both checks | Skai: income after wave 1 / wave 2 vs control | Water: both checks | Water: income after wave 1 / wave 2 vs control | Gate |
|---|---|---|---|---|---|
| `aggressive_s5` (control) | 1 of 8 | 1.000 / 1.000 | 2 of 8 | 1.000 / 1.000 | fails (as before) |
| `aggressive_s5_dd` (exception alone) | **5 of 8** | 1.184 / 1.917 | **8 of 8** | 1.150 / 1.009 | **fails on Skai** (5 of 8), passes on Water |
| `aggressive_s5_rx` (evacuation alone, same seeds) | 2 of 8 | 0.895 / 0.922 | 4 of 8 | 0.943 / 0.926 | fails |
| `aggressive_s5_rxdd` (both) | **8 of 8** | 1.048 / 1.739 | **8 of 8** | 0.960 / 1.024 | **passes on both factions** |

Reading: the "defence nearby" check is fixed by the exception (8 of 8 on both factions for both arms, control 4 and 2). The "no more than 3 workers lost in a wave" check needs the evacuation as well on Skai (`dd` alone passes it 5 of 8, `rx` alone 7 of 8, both 8 of 8). Worker deaths over the 8 games: Skai 105 (control), 68 (`dd`), 44 (`rx`), 36 (`rxdd`); Water 63, 49, 29, 26. The cost side is visible and is not small: builders walk into the raid (13 builders killed in the 8 Skai games of `rxdd`, 7 for `dd`, 1 for the control), `rxdd` idles 27 times the control's worker-seconds on Skai (72.8 against 2.75, median) and 4 times on Water, and the exception orders a defence in nearly every ordinary game (23 of 24 in each ladder run) with about one to two more defences built per game than the baseline. In ordinary games neither arm is measurably different from the baseline (`dd` 15 of 24 wins, `rxdd` 10 of 24, both `NO_MEASURABLE_EFFECT`). The response suite at seed 1234 flips `worker_raid_skai` from fail to pass for `rxdd` and nothing the other way (`dd`: no flip).

**Recommendation in short.** `aggressive_s5_rxdd`: keep as a candidate and confirm once on a second set of fresh seeds before promoting (the plan's rule for every gate; it is the first arm of the skirmish CPU plan that meets the step 2 gate). `aggressive_s5_dd`: keep as a candidate only as the control that isolates the exception (it fails the Skai gate and `rxdd` contains it). Details at the end.

## What changed

| File | Change |
|---|---|
| `rts/src/Ai/AiProfile.cs` | New optional key `use_raided_depot_defence` (`UseRaidedDepotDefence`), parsed like `use_raid_exposure`, added to the allowed-keys list; true with `use_static_defence` false is rejected. |
| `rts/src/Ai/AiBrain.cs` | `StaticDefence`, step 2 (the loop over own drop-offs, ascending ID): see the rule below. Two reason codes added to the observation notes. |
| `rts/data/ai/aggressive_s5_dd.json`, `aggressive_s5_rxdd.json` | New candidate profiles: copies of `aggressive_s5` and `aggressive_s5_rx` with only the new key added (a comment line above it) and no `skirmish_difficulty` key. No existing profile file changed. |
| `rts/tests/Sim.Tests/Ai/AiRaidDefenceTests.cs` | DD-1 to DD-6 (below). |
| `rts/tests/Sim.Tests/Ai/AiProductionTests.cs` | DD-7 (4000-tick game, pinned hash). |
| `rts/tests/Sim.Tests/Ai/AiAirFloorTests.cs`, `AiEarthAbilityTests.cs`, `AiFightTests.cs`, `AiKiteCorrectionTests.cs`, `AiOpeningTests.cs`, `AiVarietyTests.cs` | The two new IDs added to the profile lists that `aggressive_s5_rx` was added to in commit `b779392` (the six comparison helpers that skip `skirmish_difficulty` needed no change). `RX9` in `AiRaidDefenceTests.cs`: the "which shipped profiles have `use_raid_exposure`" check now also expects `aggressive_s5_rxdd`. |
| `rts/tools/BalanceHarness/RaidTrace.cs`, `GameTrace.cs`, `rts/tests/Sim.Tests/Harness/RaidTraceTests.cs` | **Observation only, not in the brief's list of allowed changes (see "Choices").** `--raid-trace` gets one `army` line per 10 game seconds (own complete army supply); `--trace` gets one summary line per player, `rule SD exempt defence orders=<n>`. The two new reason codes are added to the known codes of the existing trace test, and one test checks the `army` lines. |

Nothing under `rts/src/Sim`, `rts/src/Game` or `rts/data/tuning` changed. No number was added anywhere.

**The rule** (rule SD step 2, only with the switch on; with it off the loop is the old text path, see the proof below). For each own drop-off in ascending ID that has a raid log and meets the existing raid condition (`static_defence_after_raids` raids within `raided_window_seconds`) and whose own defences nearby are below `DefenceCap`:

1. The value cap is evaluated as before (`WithinValueCap`; never with budget queues).
2. If it passes, the defence is ordered through `BuildDefence`, as today.
3. If it refuses and `StaticDefencesNear(drop-off) == 0` (planned and under-construction defences count, as today) the drop-off is **exempt**: `BuildDefence` is called all the same. Note code `ordered_cap_exempt` when the order was emitted (any other outcome keeps the code `BuildDefence` gave: `money_short`, `no_supply`, `retry_wait` and so on).
4. If it refuses and the drop-off already has at least one defence near it, the code is `value_cap_skipped` and the loop goes on with the next drop-off (`continue`).
5. Unchanged: `DefenceCap` (2 per base), "one under construction at a time" (checked once at the top, for the whole base set), one order per think, step 3, SD-4, the budget-queue path, the site search, costs, reservations. So the exemption buys at most one defence per raided drop-off that has none, one at a time; an order that is lost (the builder dies on the way) is simply placed again at a later think, which is what the "exempt orders" counts below show.

**Switch off is byte-identical.** (1) `Dd7_CandidateGameTwiceAndSwitchOffIdentical` (`AiProductionTests`): the 4000-tick Skai versus Water game of `aggressive_s5` ends in state hash `5865c21561f4eb86`, the hash measured on an untouched copy of `origin/main` (`a07e97b`) before the change, and `aggressive_s5` with the key written `false` plays the same game command for command. (2) No existing profile file was touched. (3) The seed-1234 Skai worker-raid game keeps `b400666c894e6aa2` (`RefusalObservation_ChangesNoCommand`, part of the full suite below).

## Tests

| ID | What it shows |
|---|---|
| DD-1 (a) | Raiders (three Windrunners, sighting alone logs the raid) stand near the HQ (with its tower, listed first), depot A and depot B; the value cap refuses everywhere (no army). The HQ does not stop the loop: one tower is ordered, beside depot A; notes `ordered_cap_exempt` (A) and `not_reached_after_build_order` (B). |
| DD-2 (b) | Both depots and the HQ already have a tower: nothing is ordered, notes `value_cap_skipped`. |
| DD-3 (c) | The set-up of DD-1 with the switch off orders nothing; notes `not_reached_after_value_cap` (today's behaviour). |
| DD-4 (d) | While the first exempt tower is under construction nothing else is ordered (`defence_under_construction`); once it is finished, depot B gets its own, beside depot B. |
| DD-5 (e) | Parsing: absent means off; true with `use_static_defence` false is rejected (message names the key); false with it off is accepted; no shipped profile but `aggressive_s5_dd` and `aggressive_s5_rxdd` has it. |
| DD-6 | The two profile files differ from `aggressive_s5` and `aggressive_s5_rx` only in the `id`, the missing `skirmish_difficulty` line and the one key. |
| DD-7 (f) | `aggressive_s5_dd` and `aggressive_s5_rxdd` each play the same 4000-tick game twice with the same hash; `aggressive_s5` still ends in its pinned hash; the explicit `false` twin plays the same game. |

DD-1 to DD-4 use one hand-built scene (the greybox map, an HQ at (8, 8), depots at (18.5, 7.5) and (4.5, 18.5), three raiders at (11.5 to 13.5, 12.5), no army so that the cap always refuses); DD-3 is DD-1's scene with the switch off and shows today's behaviour.

## Measurements

All commands run from the repository root after `dotnet build rts/RtsGame.sln -c Release`. `H2` is a copy of the harness DLLs (the build that has the two observation additions), `H3` the same after the `--trace` line was added; both kept outside the repository. Scratch data is kept outside the repository. The traced output with the new `army` lines is identical to the earlier output apart from those lines (checked on the 8 seed-1234 traces). Arm names: `s5` = `aggressive_s5` (control), `dd`, `rx` = `aggressive_s5_rx`, `rxdd`.

### 1. Trace, seed 1234

```bash
for p in aggressive_s5 aggressive_s5_dd aggressive_s5_rx aggressive_s5_rxdd; do for f in skai water; do
  dotnet $H2 --data rts/data --response --profile $p --only response_worker_raid_$f.json --raid-trace $S/trace2/t_${p}_$f.jsonl
done; done
```

The raided depot is the one the first wave hit: ID 31 at (27.5, 13.5) in all eight games. "Reasons" are the notes `AiMemory.DefenceRefusals` wrote for that depot, counted per think (0.5 s) from the first wave at 120 s to the first defence order near it, or to 330 s where none was ever placed. Deaths, idle time and income by wave as the trace reports them (income = common income in the 60 s after wave 1 and in the 30 s that remain after wave 2). Harness check line: defence check / worst wave.

**Skai** (`response_worker_raid_skai.json`)

| Measure | `s5` | `dd` | `rx` | `rxdd` |
|---|---|---|---|---|
| Harness check (defence / worst wave) | fail / 4 | pass / 4 | fail / 1 | pass / 3 |
| First defence within 10 tiles of depot 31 | none (only the opening tower at the HQ, 18 tiles away) | ordered 127.5 s, builder killed at 130.85 s, ordered again 132.5 s; seen 139.75 s; finished **154.75 s** (23.5, 16.5) | none | ordered 128.5 s and 139.5 s, both builders killed (131.25 s, 146.05 s): **none ever finished at depot 31**; a later tower at the next depot (33.5, 24.5) finished at 278.4 s and satisfies the check at 330 s |
| Reasons at depot 31 | no_raid_logged 9, value_cap 46 | no_raid_logged 9, money_short 6, defence_under_construction 6, retry_wait 3, ordered_cap_exempt 2 | no_raid_logged 9, value_cap 40 | no_raid_logged 9, money_short 20, defence_under_construction 16, retry_wait 4, ordered_cap_exempt 2 |
| Reasons at the HQ (same span) | no_raid_logged 58, value_cap 362 | no_raid_logged 20, defence_under_construction 6 | no_raid_logged 51, value_cap 369 | no_raid_logged 36, defence_under_construction 63, **value_cap_skipped 321** |
| Worker deaths, wave 1 / wave 2 | 9 / 4 | 8 / 6 | 0 / 3 | 5 / 3 |
| Idle worker-seconds, wave 1 / wave 2 | 10.2 / 0.15 | 6.65 / 0.25 | 27.15 / 35.65 | 54.75 / 200.55 |
| Income after wave 1 / wave 2 | 965 / 450 | 1025 / 660 | 865 / 475 | 875 / 425 |
| Own static defences / army supply at 330 s | 1 / 1 | 2 / 9 | 1 / 2 | 2 / 4 |

**Water** (`response_worker_raid_water.json`)

| Measure | `s5` | `dd` | `rx` | `rxdd` |
|---|---|---|---|---|
| Harness check (defence / worst wave) | pass / 3 | pass / 3 | fail / 4 | pass / 1 |
| First defence within 10 tiles of depot 31 | none | ordered 132.0 s; seen 134.6 s; finished **149.6 s** (23.5, 16.5) | none | ordered 130.5 s; seen 141.1 s; finished **156.1 s** (23.5, 17.5) |
| Reasons at depot 31 | value_cap 27, not_reached_after_value_cap 37 | money_short 22, ordered_cap_exempt 1 | value_cap 27, not_reached_after_value_cap 26 | money_short 19, ordered_cap_exempt 1 |
| Reasons at the HQ (same span) | no_raid_logged 29, value_cap 391 | no_raid_logged 25 | no_raid_logged 29, value_cap 362, no_raid_in_window 29 | no_raid_logged 22 |
| Worker deaths, wave 1 / wave 2 | 10 / 3 | 6 / 0 | 0 / 4 | 1 / 0 |
| Idle worker-seconds, wave 1 / wave 2 | 8.7 / 3.25 | 0.25 / 8.75 | 35.1 / 153.55 | 18.1 / 36.2 |
| Income after wave 1 / wave 2 | 985 / 450 | 1380 / 855 | 900 / 360 | 1035 / 915 |
| Own static defences / army supply at 330 s | 1 / 7 | 3 / 21 | 1 / 1 | 3 / 7 |

What the trace shows. Before the change, the depot's own note is `value_cap` (or "not reached" behind the HQ) on every think from 120 s to 330 s, and no defence ever stands near it. With the exception the depot orders 7.5 to 12 seconds of the first wave (the first wave arrives at 120 s; the order is at 127.5 to 132.0 s) and the tower is finished 17.6 s (Water `dd`), 22.3 s (Skai `dd`) and 25.6 s (Water `rxdd`) after the order; what holds it back in those seconds is not the cap but the money (`money_short` 6 to 22 thinks): the exemption does not create money. On Skai, the builder walks into the raiders and dies: both orders of `rxdd` at depot 31 (and one of `dd`) were lost this way, which is the reverse of the plan's step 3 gate ("do not send the builder through the attack"), which this experiment does not address.

### 2. The gate on fresh seeds

**Seeds.** Base seed `B` = **7105284639182**, `--seeds 8 --seed B`, games 0 to 7, scripts `response_worker_raid_skai` and `response_worker_raid_water`, map `prototype_1v1`. Freshness, checked as in the earlier experiments: every integer of 4 or more digits on any line mentioning "seed" under `rts/docs`, `rts/tools`, `rts/tests` and `rts/data/ai_eval.json` (27,143 numbers), plus 6083519274027, 4417268905531, 5290317746113 and the never-to-use 20261128, 20261219, 20261223 were each used as a base seed for games 0 to 71 of the four raid scripts (skai, water, earth, fire) and of all 16 faction matchups on `prototype_1v1` and `greybox_1v1`, and as a literal seed: 33,946,789 distinct seeds. **None of the 440 seeds derived from B** (gate: 16; ladder: 24; the Earth and Fire scripts and the other cells: the rest; 416 distinct, the repeats are only my double listing of two cells) **is among them** (collisions 0). Two other candidates, 8836402715593 and 3951846027715, also gave 0; B was used. The checker was written for this report (`SeedDerivation.GameSeed` re-implemented, checked against 16 derived seeds the harness printed). Distinct games: each arm's 8 games per faction end in 8 different state hashes (16 simulations per arm); at metric level (same worst loss, defence result, idle time and income) the numbers of distinct games out of 8 are Skai 5 / 7 / 7 / 7 and Water 7 / 6 / 7 / 8 for `s5` / `dd` / `rx` / `rxdd`.

```bash
dotnet $H2 --data rts/data --response --profile <aggressive_s5|aggressive_s5_dd|aggressive_s5_rx|aggressive_s5_rxdd> --seeds 8 --seed 7105284639182 --jobs 2 --only response_worker_raid_<skai|water>.json --out <file>
```

The idle, income, defence-count, army and builder columns come from 64 single runs with `--raid-trace` on scratch copies of `rts/data` in which only the script's `seed` line holds the derived seed. Their harness check lines match the seeded runs on all 64 games (0 mismatches). Columns: `d` = no defence near the raided base, `l` = more than 3 workers lost in a wave; idle = worker-seconds idle in the two wave windows added; income = common income in the 60 s after wave 1 and in the 30 s that remain after wave 2; defences = own static defences in any state at 330 s; army = own complete army supply at the last 10 s sample at or before 330 s; the last column counts the orders rule SD placed with the exemption out of all the defence orders it placed (`dd`, `rxdd`; the other two arms have none).


**Skai** (s5 = control `aggressive_s5`, dd = `aggressive_s5_dd`, rx = `aggressive_s5_rx`, rxdd = `aggressive_s5_rxdd`)

| g | Worst-wave losses s5 / dd / rx / rxdd | Defence nearby | Both checks | Idle worker-s | Income after wave 1 | Income after wave 2 | Own static defences at 330 s | Army supply at 330 s | Exempt orders / defence orders (dd, rxdd) |
|---|---|---|---|---|---|---|---|---|---|
| 0 | 3 / 2 / 5 / 1 | yes / yes / no / yes | pass / pass / fail(dl) / pass | 0.4 / 0.45 / 76.05 / 31.4 | 965 / 1295 / 890 / 1110 | 450 / 890 / 390 / 1055 | 1 / 3 / 1 / 3 | 5 / 26 / 0 / 18 | 2/2, 2/2 |
| 1 | 6 / 2 / 1 / 1 | yes / yes / no / yes | fail(l) / pass / fail(d) / pass | 0.5 / 20.5 / 99.55 / 76.9 | 995 / 1570 / 970 / 1170 | 450 / 1135 / 820 / 1100 | 1 / 2 / 2 / 2 | 1 / 29 / 21 / 23 | 2/2, 3/3 |
| 2 | 2 / 3 / 2 / 2 | no / yes / no / yes | fail(d) / pass / fail(d) / pass | 0.45 / 9.45 / 244.55 / 57.2 | 1040 / 990 / 710 / 945 | 445 / 835 / 370 / 665 | 1 / 3 / 1 / 2 | 0 / 7 / 4 / 4 | 4/4, 3/3 |
| 3 | 4 / 5 / 1 / 3 | no / yes / no / yes | fail(dl) / fail(l) / fail(d) / pass | 10.35 / 6.9 / 128.35 / 229.45 | 965 / 1025 / 865 / 875 | 450 / 555 / 355 / 550 | 1 / 2 / 1 / 2 | 0 / 9 / 5 / 4 | 3/3, 4/4 |
| 4 | 6 / 2 / 2 / 1 | yes / yes / yes / yes | fail(l) / pass / pass / pass | 0.5 / 18.0 / 108.9 / 64.15 | 995 / 1570 / 970 / 1170 | 450 / 1110 / 780 / 1150 | 1 / 3 / 2 / 2 | 1 / 32 / 20 / 21 | 3/3, 3/3 |
| 5 | 4 / 5 / 1 / 3 | no / yes / no / yes | fail(dl) / fail(l) / fail(d) / pass | 10.35 / 6.9 / 128.35 / 229.45 | 965 / 1025 / 865 / 875 | 450 / 555 / 355 / 550 | 1 / 2 / 1 / 2 | 0 / 9 / 5 / 4 | 3/3, 4/4 |
| 6 | 6 / 2 / 1 / 1 | yes / yes / yes / yes | fail(l) / pass / pass / pass | 5.0 / 18.0 / 101.1 / 68.65 | 995 / 1570 / 970 / 1185 | 440 / 1115 / 800 / 900 | 1 / 3 / 2 / 2 | 1 / 32 / 26 / 25 | 3/3, 3/3 |
| 7 | 4 / 4 / 1 / 3 | no / yes / no / yes | fail(dl) / fail(l) / fail(d) / pass | 10.35 / 6.9 / 200.0 / 255.3 | 965 / 1025 / 865 / 875 | 450 / 635 / 440 / 425 | 1 / 2 / 1 / 2 | 0 / 9 / 1 / 4 | 3/3, 4/4 |

**Water** (s5 = control `aggressive_s5`, dd = `aggressive_s5_dd`, rx = `aggressive_s5_rx`, rxdd = `aggressive_s5_rxdd`)

| g | Worst-wave losses s5 / dd / rx / rxdd | Defence nearby | Both checks | Idle worker-s | Income after wave 1 | Income after wave 2 | Own static defences at 330 s | Army supply at 330 s | Exempt orders / defence orders (dd, rxdd) |
|---|---|---|---|---|---|---|---|---|---|
| 0 | 2 / 2 / 1 / 2 | no / yes / yes / yes | fail(d) / pass / pass / pass | 0.5 / 3.55 / 53.75 / 63.85 | 1135 / 1255 / 1070 / 1090 | 870 / 825 / 870 / 860 | 1 / 2 / 2 / 3 | 15 / 27 / 27 / 22 | 3/3, 4/4 |
| 1 | 3 / 2 / 1 / 2 | yes / yes / no / yes | pass / pass / fail(d) / pass | 25.4 / 24.35 / 71.15 / 94.1 | 1500 / 1560 / 900 / 1045 | 870 / 870 / 690 / 840 | 2 / 3 / 2 / 3 | 26 / 24 / 22 / 24 | 3/3, 3/3 |
| 2 | 4 / 3 / 9 / 1 | no / yes / no / yes | fail(dl) / pass / fail(dl) / pass | 29.2 / 3.0 / 58.75 / 51.2 | 895 / 1305 / 715 / 1145 | 845 / 875 / 435 / 880 | 1 / 3 / 1 / 3 | 18 / 23 / 12 / 17 | 2/2, 4/4 |
| 3 | 3 / 3 / 1 / 1 | no / yes / yes / yes | fail(d) / pass / pass / pass | 0.5 / 26.0 / 106.65 / 48.35 | 1200 / 1480 / 1275 / 965 | 825 / 890 / 875 / 865 | 2 / 3 / 2 / 3 | 25 / 27 / 17 / 18 | 3/3, 3/3 |
| 4 | 2 / 2 / 1 / 2 | no / yes / yes / yes | fail(d) / pass / pass / pass | 7.0 / 3.55 / 57.7 / 63.8 | 1135 / 1255 / 1070 / 1090 | 840 / 825 / 870 / 855 | 1 / 2 / 2 / 3 | 13 / 27 / 26 / 17 | 3/3, 3/3 |
| 5 | 4 / 3 / 4 / 1 | no / yes / no / yes | fail(dl) / pass / fail(dl) / pass | 37.65 / 5.5 / 251.45 / 92.4 | 895 / 1305 / 715 / 1150 | 450 / 830 / 465 / 865 | 1 / 3 / 1 / 2 | 6 / 24 / 2 / 22 | 3/3, 3/3 |
| 6 | 2 / 2 / 1 / 2 | no / yes / yes / yes | fail(d) / pass / pass / pass | 7.0 / 3.55 / 53.75 / 66.4 | 1135 / 1255 / 1070 / 1090 | 840 / 825 / 870 / 860 | 1 / 2 / 2 / 3 | 13 / 27 / 27 / 22 | 3/3, 4/4 |
| 7 | 1 / 1 / 3 / 1 | yes / yes / no / yes | pass / pass / fail(d) / pass | 41.5 / 24.45 / 168.15 / 99.95 | 1610 / 1635 / 1225 / 1090 | 1180 / 1065 / 520 / 1010 | 2 / 3 / 1 / 3 | 30 / 27 / 0 / 14 | 3/3, 5/5 |

**Gate** (the plan's proposal, unchanged: both raid checks pass on at least 6 of 8 seeds per faction, and median common income in the minute after each wave at least 90% of the unchanged CPU on matched seeds; deaths, idle time and income are reported separately)

| | Skai: `s5` / `dd` / `rx` / `rxdd` | Water: `s5` / `dd` / `rx` / `rxdd` |
|---|---|---|
| Both checks pass (of 8) | 1 / 5 / 2 / **8** | 2 / **8** / 4 / **8** |
| Loss check alone (of 8) | 2 / 5 / 7 / 8 | 6 / 8 / 6 / 8 |
| Defence-nearby check alone (of 8) | 4 / 8 / 2 / 8 | 2 / 8 / 4 / 8 |
| Median worst-wave losses | 4 / 2.5 / 1 / 1.5 | 2.5 / 2 / 1 / 1.5 |
| Total worker deaths in the 8 games | 105 / 68 / 44 / 36 | 63 / 49 / 29 / 26 |
| Paired against the control on worst-wave losses (better / worse / equal) | n/a / 4 / 3 / 1 / 6 / 1 / 1 / 7 / 0 / 1 | n/a / 3 / 0 / 5 / 5 / 2 / 1 / 4 / 0 / 4 |
| Median idle worker-seconds | 2.75 / 8.2 / 118.6 / 72.8 | 16.2 / 4.5 / 65.0 / 65.1 |
| Income after wave 1, median (candidate / control) | 980 / 1160 (1.184) / 877.5 (0.895) / 1027.5 (1.048) | 1135 / 1305 (1.150) / 1070 (0.943) / 1090 (0.960) |
| Income after wave 2 (30 s window), median | 450 / 862.5 (1.917) / 415 (0.922) / 782.5 (1.739) | 842.5 / 850 (1.009) / 780 (0.926) / 862.5 (1.024) |
| Own static defences at 330 s, median (sum of 8) | 1 (8) / 2.5 (20) / 1 (11) / 2 (17) | 1 (11) / 3 (21) / 2 (13) / 3 (23) |
| Army supply at 330 s, median (sum of 8) | 0.5 (8) / 17.5 (153) / 5 (82) / 11 (103) | 16.5 (146) / 27 (206) / 19.5 (133) / 20 (156) |
| Builders (workers with a build order) killed | 1 / 7 / 1 / 13 | 1 / 9 / 0 / 5 |
| Orders placed with the exemption (games with at least one) | 0 / 23 (8) / 0 / 26 (8) | 0 / 23 (8) / 0 / 29 (8) |
| **Gate** | fail (1 of 8) / **fail (5 of 8)** / fail (2 of 8; income after wave 1 0.895) / **pass** | fail (2 of 8) / **pass** / fail (4 of 8) / **pass** |

What this says.

- **Defence-nearby:** fixed by the exception on every seed of both factions, in both arms that carry it (8 of 8; the control passes 4 and 2). It is satisfied at 330 s whatever the earlier fate of the first order, because the check accepts a tower of any state at any depot that is the nearest drop-off at that second.
- **Losses:** the exception alone helps (Skai worst-wave median 4 to 2.5, total deaths 105 to 68; Water 63 to 49) but not enough to pass the loss check on Skai games 3, 5 and 7 (5, 5 and 4 lost). With the evacuation (`rxdd`) it passes 8 of 8 on both factions and the deaths are the lowest of the four arms. This is the first arm to pass both checks on both factions; the paired comparison on worst-wave losses against the control is 7 better, 0 worse, 1 equal on Skai and 4 / 0 / 4 on Water.
- **Income:** the bar is met by `dd` and `rxdd` on both factions (lowest ratio 0.960, Water after wave 1 for `rxdd`; `rx` alone misses on Skai by 0.5 points as before: 0.895). The after-wave-2 window is 30 s long, so it is noisy; on Skai it doubles for `dd` and `rxdd` because the control loses the workers.
- **Idle time:** `rxdd` idles 27 times the control on Skai (median 72.8 against 2.75 worker-seconds) and 4 times on Water; `dd` alone does not idle (8.2 and 4.5). The evacuation's idle cost is unchanged by the exception (`rx` 118.6 and 65.0). The plan asks that mass idling must not look like success; deaths and income are reported above and both improve, but the idle cost is still there.
- **Cost of the tower:** the exception adds defences by 330 s (median 2.5 for `dd` and 2 for `rxdd` against 1 on Skai; 3 and 3 against 1 on Water) and loses builders on the way (13 killed in the 8 Skai games of `rxdd`, 9 in the 8 Water games of `dd`; the control and `rx` lose 0 or 1). Army supply at 330 s is not lower with the exception: it is higher in both factions (Skai 17.5 and 11 against 0.5; Water 27 and 20 against 16.5), because fewer workers die and the economy is larger. No minimum army budget exists in this design (none was asked for as a number, and none was added; the cap's own purpose, a defence share of the army, is simply not applied to the exempt drop-off).
- **Honest limits:** 8 seeds per faction and a 6 of 8 bar cannot tell a 50% from a 90% pass rate; the control passes 1 and 2 of 8, `rxdd` 8 and 8, which is a large gap but one sample. The plan's rule is to confirm a gate once more on fresh seeds; that was not done (see "Not checked").

### 3. Side effects

**The response suite, seed 1234, all 10 scenarios** (`dotnet $H2 --data rts/data --response --profile <id>`)

| Scenario | `aggressive_s5` | `aggressive_s5_dd` | `aggressive_s5_rxdd` |
|---|---|---|---|
| roc_rush_skai | PASS (19 AA units) | PASS (20) | PASS (16) |
| roc_rush_water | PASS (2) | PASS (4) | PASS (4) |
| mass_pummeler_skai | FAIL (-0.226) | FAIL (-0.212) | FAIL (+0.030) |
| mass_pummeler_water | FAIL (-0.036) | FAIL (+0.004) | FAIL (+0.008) |
| mass_windrunner_skai | PASS (1.667) | PASS (1.762) | PASS (1.229) |
| mass_windrunner_water | PASS (1.675) | PASS (2.000) | PASS (1.164) |
| worker_raid_skai | FAIL (4 lost, no defence) | FAIL (4 lost, defence yes) | **PASS** (3, defence yes) |
| worker_raid_water | PASS (3) | PASS (3) | PASS (1) |
| turtle_skai | FAIL (45 supply lost) | FAIL (45) | FAIL (45) |
| turtle_water | PASS (14) | PASS (14) | PASS (12) |
| Total | 6 of 10 | 6 of 10 | 7 of 10 |

No scenario flips from pass to fail for either candidate; `rxdd` flips `worker_raid_skai` from fail to pass (the scenario it targets). Single seed, not guard-checked. The two `mass_pummeler` rows stay failing for all three (the metric moves a little, the check does not). The trade ratio of `rxdd` in the two `mass_windrunner` scenarios is lower (1.229 and 1.164 against 1.667 and 1.675), still passing: the only visible price among the scenarios; the cause was not examined.

**Ladder, `prototype_1v1`, 24 mirror games per candidate** (`aggressive_s5` is baseline A, the candidate is B; 12 Skai mirror and 12 Water mirror; seats by the ladder rule; base seed 7105284639182, the gate's fresh base: 0 of 24 derived seeds collide; 40 of 40 derived seeds equal the ones in the harness records)

```bash
dotnet $H2 --data rts/data --ladder --profile-a aggressive_s5 --profile-b <aggressive_s5_dd|aggressive_s5_rxdd> --games 12 --maps prototype_1v1 --matchups skai_vs_skai,water_vs_water --seed 7105284639182 --jobs 3 --out $S/ladder/<profile>
```

| Candidate | Cell | Games | Candidate wins | Median end tick (seconds) |
|---|---|---:|---:|---|
| `aggressive_s5_dd` | Skai mirror | 12 | 8 | 11820 (591.0 s) |
| | Water mirror | 12 | 7 | 13553.5 (677.7 s) |
| | All | 24 | **15** | 13218.5 (660.9 s) |
| `aggressive_s5_rxdd` | Skai mirror | 12 | 5 | 12869 (643.5 s) |
| | Water mirror | 12 | 5 | 12692 (634.6 s) |
| | All | 24 | **10** | 12859.5 (643.0 s) |

The harness's own lines: `dd`: `LADDER ... wins=15 fraction=0.625 distinct=24 ... bar=0.650 FAIL`, `EFFECT ... p=0.3075 advantage=+12.5 interval=[-9.5,+31.3] mde=28.6 verdict=NO_MEASURABLE_EFFECT`. `rxdd`: `wins=10 fraction=0.417 ... bar=0.650 FAIL`, `EFFECT ... p=0.5413 advantage=-8.3 interval=[-27.9,+13.4] mde=28.6 verdict=NO_MEASURABLE_EFFECT`. 24 distinct games each; determinism spot check 2 games, 0 mismatches. Reading: neither arm is shown to be better or worse than the baseline in ordinary games; the harness bar (0.65) is a strength bar for a candidate that is supposed to win more, which this change does not claim; the intervals are about 40 points wide.

**Per game: whether the exemption fired and how many defences were built.** The ladder record has no defence information. The `--trace` output of the same 48 games (same seeds and seats; the game seed, end tick and state hash printed by `--trace` equal the ladder record's in all 48) was used, with a one-line harness addition (`rule SD exempt defence orders=<n>`, read from `AiMemory.DefenceRefusals`; see "Choices"). "Exempt orders" counts orders placed with the exemption (it can exceed the number of towers because a lost order is placed again); "defences built" = own static defences placed in the game (towers or turrets, destroyed ones included), candidate then baseline.

```bash
dotnet $H3 --data rts/data --trace --profile-a aggressive_s5 --profile-b <candidate> --map prototype_1v1 --matchup <skai_vs_skai|water_vs_water> --seed 7105284639182 --game <g> --out <file>
```

Summary: the exemption fired in **23 of 24** games for `dd` and 23 of 24 for `rxdd` (the one game without it is Skai game 2 in both runs, where the candidate sat in slot 0 and won). Median defences built: `dd` 6 against the baseline's 5 in the same games; `rxdd` 7 against 5.


| Cell | Game | `dd`: seat / result / exempt orders / defences built (candidate, baseline) / end tick | `rxdd`: same |
|---|---:|---|---|
| skai | 0 | slot 1 / lost / 4 / 7, 6 / 15349 | slot 1 / lost / 5 / 4, 7 / 14122 |
| skai | 1 | slot 1 / won / 5 / 5, 4 / 9590 | slot 1 / lost / 6 / 8, 8 / 12861 |
| skai | 2 | slot 0 / won / 0 / 7, 3 / 11216 | slot 0 / won / 0 / 3, 2 / 10431 |
| skai | 3 | slot 0 / lost / 4 / 4, 7 / 12424 | slot 0 / lost / 9 / 8, 7 / 21294 |
| skai | 4 | slot 1 / lost / 9 / 5, 6 / 9617 | slot 1 / lost / 4 / 3, 3 / 11053 |
| skai | 5 | slot 1 / won / 5 / 8, 5 / 19241 | slot 1 / won / 4 / 9, 5 / 16953 |
| skai | 6 | slot 0 / won / 5 / 6, 6 / 11051 | slot 0 / lost / 5 / 8, 7 / 15574 |
| skai | 7 | slot 0 / lost / 5 / 6, 8 / 14659 | slot 0 / won / 3 / 7, 4 / 10164 |
| skai | 8 | slot 1 / won / 5 / 7, 6 / 10842 | slot 1 / lost / 4 / 5, 5 / 10144 |
| skai | 9 | slot 1 / won / 3 / 6, 4 / 10161 | slot 1 / lost / 5 / 5, 9 / 12858 |
| skai | 10 | slot 0 / won / 5 / 6, 4 / 13140 | slot 0 / won / 4 / 7, 4 / 12877 |
| skai | 11 | slot 0 / won / 5 / 7, 4 / 13061 | slot 0 / won / 3 / 7, 6 / 13928 |
| water | 0 | slot 1 / lost / 11 / 6, 6 / 12939 | slot 1 / lost / 7 / 7, 5 / 12739 |
| water | 1 | slot 1 / won / 4 / 6, 5 / 11897 | slot 1 / lost / 2 / 5, 9 / 15947 |
| water | 2 | slot 0 / won / 2 / 7, 7 / 13422 | slot 0 / lost / 3 / 7, 5 / 13163 |
| water | 3 | slot 0 / lost / 6 / 5, 5 / 11590 | slot 0 / lost / 1 / 3, 5 / 12219 |
| water | 4 | slot 1 / won / 5 / 8, 5 / 20024 | slot 1 / lost / 7 / 7, 5 / 11735 |
| water | 5 | slot 1 / lost / 6 / 9, 5 / 13650 | slot 1 / won / 9 / 9, 4 / 19623 |
| water | 6 | slot 0 / lost / 9 / 8, 5 / 17123 | slot 0 / won / 12 / 7, 5 / 11912 |
| water | 7 | slot 0 / won / 2 / 6, 5 / 14548 | slot 0 / lost / 5 / 7, 5 / 11136 |
| water | 8 | slot 1 / won / 2 / 6, 6 / 13800 | slot 1 / won / 6 / 7, 4 / 11740 |
| water | 9 | slot 1 / won / 3 / 6, 4 / 13457 | slot 1 / won / 4 / 8, 4 / 15498 |
| water | 10 | slot 0 / won / 2 / 6, 5 / 14610 | slot 0 / lost / 4 / 7, 4 / 12645 |
| water | 11 | slot 0 / lost / 7 / 6, 4 / 13297 | slot 0 / won / 4 / 5, 5 / 14860 |

### 4. Mobile defenders against a tower for the same job (existing numbers, different seeds)

The plan asks to compare the exception with spending the same money on mobile defenders. Nothing new was built. `aggressive_s5_rxr` (the evacuation plus `use_raid_response`, which sends army units to a raid) was measured in [raid_exposure_2](../raid_exposure_2/README.md) on base seed 6083519274027; `rx` was measured there too, and again here on base seed 7105284639182, which makes the `rx` rows a check on how much the two seed sets differ.

| Measure (8 games per faction) | `rx`, old seeds | `rxr`, old seeds | `rx`, **new seeds** | `rxdd`, **new seeds** |
|---|---|---|---|---|
| Skai: both checks / loss check / defence check | 3 / 8 / 3 | 0 / 8 / 0 | 2 / 7 / 2 | **8 / 8 / 8** |
| Water: both checks / loss check / defence check | 1 / 6 / 1 | 1 / 4 / 1 | 4 / 6 / 4 | **8 / 8 / 8** |
| Control (`aggressive_s5`) both checks, Skai / Water | 0 / 3 | 0 / 3 | 1 / 2 | 1 / 2 |
| Worker deaths, Skai / Water | 39 / 26 | 43 / 43 | 44 / 29 | 36 / 26 |
| Income after wave 1 (candidate / control), Skai / Water | 0.896 / 0.939 | 0.927 / 0.923 | 0.895 / 0.943 | 1.048 / 0.960 |
| Income after wave 2, Skai / Water | 1.056 / 0.653 | 1.150 / 0.938 | 0.922 / 0.926 | 1.739 / 1.024 |
| Median idle worker-seconds, Skai / Water | 108.9 / 181.4 | 173.0 / 115.1 | 118.6 / 65.0 | 72.8 / 65.1 |
| Ladder wins of 24 (own base seed each) | 16 | 8 | not run | 10 |
| Defences at 330 s, army supply at 330 s | not recorded | not recorded | 1 / 5 (Skai median), 2 / 19.5 (Water) | 2 / 11 (Skai), 3 / 20 (Water) |

What can be concluded. On both seed sets the control and `rx` are in the same range (control 0 and 3 of 8 on the old seeds, 1 and 2 on the new; `rx` 3 and 1, then 2 and 4), so the two sets are about equally hard, and `rxr` (mobile defenders) did not move the defence check at all (0 and 1 of 8) while `rxdd` (a tower at the raided depot) passes it 8 and 8. Nothing in the old `rxr` numbers comes near that. What cannot be concluded: this is not the paired comparison the plan asks for (different seeds, `rxr` never ran on the new ones); "the same money" was not measured (the old report has no spending, tower or army column; here the tower costs one defence per raided depot and the army supply at 330 s is not lower); the check "defence nearby" is by construction answered by a tower and cannot be answered by mobile defenders, so it favours the tower arm; the loss check, which mobile defenders could answer, is 8 of 8 for both on Skai and 4 of 8 (`rxr`) against 8 of 8 (`rxdd`) on Water. If the question matters for a decision, the `rxr` row must be run on the new seeds (one command, 16 games and 16 traces).

## Choices (the brief was ambiguous or could not be built as written)

- **Harness additions.** The brief limited the change to AI code and profile data. The "army supply at 330 s" column (measurement 2) and "whether the exemption fired" (measurement 3) cannot be had without the harness: the trace had no army supply, and the ladder record has no defence information. I added two read-only observations to `rts/tools/BalanceHarness` (`army` lines in `--raid-trace`, one summary line in `--trace`), with a test, and checked that all traced output is otherwise identical (8 seed-1234 traces compared line by line). Nothing under `rts/src` was involved. If you prefer no harness change, drop `RaidTrace.cs`, `GameTrace.cs` and `RaidTraceTests.cs`'s new test; the rest stands and the two columns disappear.
- **"Exempt order" note.** `ordered_cap_exempt` is written only when the cap would have refused and the order was emitted; an order the cap would have allowed anyway keeps the plain `ordered`. A skipped drop-off is `value_cap_skipped`, written only with the switch on (with it off the old `value_cap` and `not_reached_after_value_cap` codes are written exactly as before).
- **"Without a defence" is `StaticDefencesNear == 0`** as specified: within `field_max_distance_tiles` (10 tiles) of the drop-off, planned, under construction or complete, and counting a tower that stands near the HQ and near the depot both. A tower anywhere else on the map does not exempt.
- **"Keep a minimum army budget"** (plan text) has no number in this experiment, as instructed. Money is the only brake besides the existing ones (`DefenceCap`, one under construction at a time, supply, `money_short`).
- **The matched control** for the gate is `aggressive_s5` on the same derived seeds, played again here; the earlier reports' control numbers are on other seeds.

## Not checked

- A confirmation on a second set of fresh seeds (the plan's rule "confirmed once on fresh seeds"; `rxdd` passed the bars, so this is the next step, about 25 minutes of CPU for 64 games and traces).
- Earth and Fire (the scripts are not built; the scenario list is pinned by tests).
- Why the builder is not sent along a safe route or held back while the raiders stand at the site: 13 builders died in the 8 Skai games of `rxdd` (this is plan step 3's own "siege" gate and was not touched).
- Anything the exemption does on the Unity side: the candidates are hidden profiles (no `skirmish_difficulty`) and are not offered in the menu.
- Interaction with `use_budget_queues` (the exemption applies only when the cap would refuse, and the cap is skipped with queues; untested with queues on) and with `use_threat_defence` (SD-4 still runs after step 2 as before).
- The `rxr` row on the new seeds (see measurement 4), a `use_raid_response` plus exception arm, and any margin or `DefenceCap` other than today's.
- Why `rxdd` trades worse in the two `mass_windrunner` scenarios (1.2 against 1.7) and whether that repeats on other seeds; the response suite was run on seed 1234 only and was not guard-checked.
- A seeded ladder of more than 24 games per candidate or the paired ladder: 24 mirror games cannot see an effect smaller than about 29 points (the harness's `mde=28.6`).
- Cross-faction games, other maps, and a human-play check.
- The Ai test chunk of the final run (below) ran on the code before the harness additions; only the harness tests and the tests that read `GameTrace` were re-run after them.

## Recommendation

- **`aggressive_s5_rxdd`: keep as a candidate; confirm on a second fresh seed set, then promote to `aggressive_s5`.** It is the first arm of the plan to pass the step 2 gate (both checks 8 of 8 on both factions, income at 0.96 to 1.74 of the control's, deaths 105 to 36 on Skai and 63 to 26 on Water), it flips one response scenario to pass and none to fail, and it is not measurably different in ordinary games. Against promoting now: the gate is one sample of 8; it idles 4 to 27 times the control's worker-seconds; it costs builders; and the exception fires in 23 of 24 ordinary games, where the ladder shows no gain (10 of 24 wins, interval -28 to +13 points). If the confirmation passes, the remaining blemishes are the builder deaths and the idle time, which are step 3's and step 2's own open items.
- **`aggressive_s5_dd`: keep as a candidate, do not promote.** Passes Water (8 of 8) and the defence check on both factions, fails the Skai gate (5 of 8: the loss check), idle time is as the control's, ladder 15 of 24 (no measurable effect, harness bar 0.65 missed at 0.625). Its value is as the control that shows the exception alone; `rxdd` contains it and does more. If a smaller change is wanted first, `dd` is the one without the idle cost.
- **The code (`use_raided_depot_defence`) stays regardless**, default off.

## Test run

Build: `dotnet build rts/RtsGame.sln -c Release`: 0 warnings, 0 errors (before and after the harness additions).

`dotnet test` in chunks on commit `f4d0fad` (the code and the profiles, Release, warnings as errors): `FullyQualifiedName~Sim.Tests.Ai` 561 passed (1 h 5 m; the earlier 554 plus DD-1 to DD-7); `FullyQualifiedName!~Sim.Tests.Ai`: Rts.Sim.Tests 1042 passed (42 m), Rts.Replay.Tests 33 passed, Rts.Net.Tests 33 passed: **1669 passed, 0 failed**. After that the harness additions (`RaidTrace.cs`, `GameTrace.cs`, one new test) were made; on the final tree the tests that run the harness trace code were run again: `Sim.Tests.Harness` plus `AiOpeningTests`, `AiThreatMapTests`, `AiMechanicTests`, `AiEconomyCalcTests` and `RecastIntegrationTests` (the files that use `GameTrace` or `RaidTrace`): 271 passed (40 m), 0 failed. The remaining Ai tests were not re-run after the harness edit (they do not read the changed files; see "Not checked").

New tests: DD-1 to DD-6 in `AiRaidDefenceTests`, DD-7 in `AiProductionTests`, `ShortRaid_WritesArmyLines` in `RaidTraceTests`. Edited tests: the profile lists named above and `RX9` (one expectation). No pinned hash was edited.

## Confirmation (second seed set)

Fixed in advance by the coordinator; no code, profile, threshold, seed or arm was changed after seeing results. Two arms only: control `aggressive_s5` and `aggressive_s5_rxdd`, on the branch tree that is code-identical to `main` (`3451bff`).

**Verdict: NOT CONFIRMED.** On Skai the arm passes (6 of 8 on both checks, exactly the bar; income 0.974 and 1.372 of the control's). On Water both checks pass 8 of 8, but the median income in the minute after wave 1 is **0.895** of the control's, below the 0.90 bar by half a point. By the rule as written (both checks on at least 6 of 8 per faction **and** income at least 0.90 after each wave) Water fails, so the gate is not confirmed. The first set passed it with 0.960 on that cell; the control's income on these Water seeds is higher (1165 against 1135).

### Seeds
Base seed **8836402715593**, `--seeds 8 --seed 8836402715593`, games 0 to 7, `prototype_1v1`. Freshness: the checker of measurement 2, rerun with 7105284639182 added to the spent bases (27,144 numbers from the repository's "seed" lines, plus the three listed and the three never-to-use seeds; 8836402715593 and 3951846027715 are left out of the spent set because only this report's own text names them as candidates). Each used as a base for games 0 to 71 of the four raid scripts and all 16 matchups on two maps, and as a literal. **0 of the 440 derived seeds collide** (416 distinct, as before), and the base is not itself a spent seed, so the second candidate was not needed. The 16 gate seeds and 24 ladder seeds equal the harness records' (checked). Every arm's 8 games per faction have 8 distinct state hashes; distinct at metric level: Skai 6 / 7 and Water 7 / 8 (control / `rxdd`).

### Gate, same commands as measurement 2 (`--seeds 8 --seed 8836402715593 --jobs 3`, then 32 single `--raid-trace` runs on scratch data copies; harness check lines match the seeded runs on all 32 games)

| | Skai: control / `rxdd` | Water: control / `rxdd` |
|---|---|---|
| Both checks pass (of 8) | 1 / **6** | 2 / **8** |
| Loss check alone | 2 / 6 | 7 / 8 |
| Defence-nearby check alone | 1 / 8 | 2 / 8 |
| Median worst-wave losses | 4 / 3 | 3 / 1 |
| Total worker deaths in 8 games | 109 / 41 | 78 / 23 |
| Paired on worst-wave losses (better / worse / equal) | n/a / 6 / 1 / 1 | n/a / 7 / 0 / 1 |
| Median idle worker-seconds | 7.7 / 87.8 | 3.2 / 57.6 |
| Income after wave 1, median (`rxdd` / control) | 965 / 940 (**0.974**) | 1165 / 1042.5 (**0.895**) |
| Income after wave 2 (30 s window), median | 450 / 617.5 (1.372) | 825 / 865 (1.048) |
| Own static defences at 330 s, median (sum) | 1 (8) / 2 (17) | 1.5 (12) / 3 (22) |
| Army supply at 330 s, median (sum) | 3.5 (26) / 7 (87) | 21.5 (155) / 18.5 (158) |
| Builders killed | 0 / 12 | 2 / 5 |
| Orders placed with the exemption (games) | 0 / 26 (8) | 0 / 21 (8) |
| Distinct state hashes | 8 / 8 | 8 / 8 |
| **Verdict** | control fails; **`rxdd` passes** (6 of 8, income 0.974 and 1.372) | control fails; **`rxdd` fails on income after wave 1 (0.895)**, checks 8 of 8 |

Per game (control / `rxdd`; idle, income and defence columns as in measurement 2):

**Skai** (control / `rxdd`)

| g | Worst-wave losses | Defence nearby | Both checks | Idle worker-s | Income after wave 1 | Income after wave 2 | Defences at 330 s | Army supply at 330 s |
|---|---|---|---|---|---|---|---|---|
| 0 | 5 / 1 | no / yes | fail(dl) / pass | 5.0 / 79.5 | 880 / 1455 | 450 / 1025 | 1 / 1 | 5 / 18 |
| 1 | 4 / 3 | no / yes | fail(dl) / pass | 10.35 / 229.45 | 965 / 875 | 450 / 550 | 1 / 2 | 0 / 4 |
| 2 | 3 / 1 | yes / yes | pass / pass | 10.9 / 35.2 | 945 / 1120 | 440 / 845 | 1 / 3 | 4 / 17 |
| 3 | 4 / 3 | no / yes | fail(dl) / pass | 10.35 / 229.45 | 965 / 875 | 450 / 550 | 1 / 2 | 0 / 4 |
| 4 | 2 / 4 | no / yes | fail(d) / fail(l) | 0.4 / 96.0 | 1055 / 945 | 445 / 685 | 1 / 3 | 3 / 4 |
| 5 | 5 / 5 | no / yes | fail(dl) / fail(l) | 0.35 / 68.35 | 1060 / 935 | 440 / 450 | 1 / 2 | 4 / 10 |
| 6 | 6 / 1 | no / yes | fail(dl) / pass | 5.0 / 76.35 | 995 / 1170 | 485 / 1100 | 1 / 2 | 9 / 26 |
| 7 | 4 / 3 | no / yes | fail(dl) / pass | 10.35 / 255.3 | 965 / 875 | 450 / 425 | 1 / 2 | 1 / 4 |

**Water** (control / `rxdd`)

| g | Worst-wave losses | Defence nearby | Both checks | Idle worker-s | Income after wave 1 | Income after wave 2 | Defences at 330 s | Army supply at 330 s |
|---|---|---|---|---|---|---|---|---|
| 0 | 3 / 1 | no / yes | fail(d) / pass | 0.5 / 45.8 | 1195 / 1045 | 805 / 865 | 2 / 3 | 27 / 19 |
| 1 | 4 / 1 | no / yes | fail(dl) / pass | 8.15 / 89.9 | 895 / 1150 | 830 / 865 | 1 / 2 | 16 / 23 |
| 2 | 3 / 1 | yes / yes | pass / pass | 11.95 / 29.4 | 985 / 1010 | 450 / 835 | 1 / 3 | 7 / 17 |
| 3 | 3 / 2 | no / yes | fail(d) / pass | 0.5 / 45.7 | 1225 / 1050 | 875 / 835 | 2 / 2 | 28 / 31 |
| 4 | 3 / 2 | no / yes | fail(d) / pass | 0.5 / 61.2 | 1215 / 1040 | 820 / 855 | 2 / 3 | 27 / 18 |
| 5 | 3 / 1 | yes / yes | pass / pass | 11.95 / 61.4 | 985 / 1010 | 450 / 870 | 1 / 3 | 7 / 15 |
| 6 | 3 / 1 | no / yes | fail(d) / pass | 0.5 / 53.95 | 1195 / 965 | 855 / 870 | 2 / 3 | 24 / 15 |
| 7 | 2 / 2 | no / yes | fail(d) / pass | 5.8 / 68.85 | 1135 / 1090 | 865 / 870 | 1 / 3 | 19 / 20 |

### Ladder (information, not a gate)

```bash
dotnet $H2 --data rts/data --ladder --profile-a aggressive_s5 --profile-b aggressive_s5_rxdd --games 12 --maps prototype_1v1 --matchups skai_vs_skai,water_vs_water --seed 8836402715593 --jobs 3 --out $S/c2/ladder
```

| Cell | Games | `rxdd` wins | Median end tick (seconds) |
|---|---:|---:|---|
| Skai mirror | 12 | 7 | 12828.5 (641.4 s) |
| Water mirror | 12 | 5 | 13426 (671.3 s) |
| All | 24 | **12** | 13400.5 (670.0 s) |

Harness: `LADDER ... wins=12 fraction=0.500 distinct=24 ... bar=0.650 FAIL`; `EFFECT ... advantage=+0.0 interval=[-20.9,+20.9] p=1.0000 mde=28.6 verdict=NO_MEASURABLE_EFFECT`. **Pooled after the fact** with the first 24 (10 of 24, base 7105284639182): **22 of 48**, two-sided exact binomial p against 0.5 = **0.67**. No measurable effect in ordinary games, as before.

### Full suite, one pass

`dotnet test rts/RtsGame.sln -c Release` on the branch tree (code-identical to `main` at `3451bff`: no difference in `rts/src`, `rts/data`, `rts/tests`, `rts/tools`): Rts.Sim.Tests 1604 passed (1 h 39 m), Rts.Replay.Tests 33 passed, Rts.Net.Tests 33 passed: **1670 passed, 0 failed**, one pass.

### What this changes in the recommendation

The first set's pass is not reproduced under the fixed rule: Skai holds (6 of 8, at the bar), Water misses the income bar after wave 1 by half a point (0.895) although it passes both checks 8 of 8 and lowers deaths from 78 to 23. Over both sets `rxdd` still passes both raid checks in 30 of 32 Skai and Water games against 6 of 32 for the control, and still kills far fewer workers (Skai 36 and 41 against 105 and 109; Water 26 and 23 against 63 and 78), at 4 to 27 times the control's idle worker-seconds and 12 to 13 builders lost per 8 Skai games; the ladder shows no effect. Promotion by the plan's own rule is therefore not supported; whether a half-point income miss in a 30 s-to-60 s median should block it is the coordinator's call, not changed here.

Not checked in this section: a third seed set; the `dd` arm on these seeds; Earth and Fire; the builder-safety question; whether the Water income ratio would move with more seeds (it is a median of 8).
