<!-- rts/docs/reports/skirmish_cpu/builder_safety/README.md: experiment of skirmish CPU plan step 3 (siege gate: "do not send the builder through the attack"): switch use_builder_safety makes TryBuild refuse while a visible armed enemy reaches the site or the builder's way; candidate aggressive_s5_rxdb; trace, gate on fresh seeds, side effects. -->
# Builder safety: no build order into a visible raid

[Plan, step 3](../PLAN.md) · [Previous: depot_defence](../depot_defence/README.md) · Branch `review/builder-safety`, cut from `main` at `1e1e68d` · Nothing was tuned after seeing results. The rule, the one arm, the bars and the seeds were fixed before the first run. Nulls are reported as nulls.

## Result in one paragraph

**The rule does what it says and does not pass the gate.** With `use_builder_safety` on (candidate `aggressive_s5_rxdb` = `aggressive_s5_rxdd` plus the key), no builder is sent into a visible raid: builders killed fall from 13 to 0 in the 8 Skai games and from 5 to 2 in the 8 Water games, and worker deaths fall further (Skai 38 to 14, Water 27 to 16, control 110 and 76). But the "defence nearby" check suffers, because the defence is simply not built while the raiders stand there: both checks pass on **4 of 8 Skai games (gate fails: bar 6)** and 7 of 8 Water games (passes). Income is not the problem (Skai 1.018 and 1.533, Water 0.958 and 1.026 of the control's). The unchanged `aggressive_s5_rxdd` passes both factions on these third fresh seeds (8 of 8 and 8 of 8, income at least 0.937), so over the three fresh seed sets it has passed both checks in 46 of 48 games against 8 of 48 for the control. In 24 mirror games `rxdb` is not measurably different from the baseline (13 of 24). Switch off is byte-identical.

| Arm | Skai: both checks | Skai: income after wave 1 / wave 2 vs control | Water: both checks | Water: income after wave 1 / wave 2 vs control | Gate |
|---|---|---|---|---|---|
| `aggressive_s5` (control) | 1 of 8 | 1.000 / 1.000 | 1 of 8 | 1.000 / 1.000 | fails |
| `aggressive_s5_rxdd` | **8 of 8** | 1.043 / 1.606 | **8 of 8** | 0.937 / 0.997 | passes both |
| `aggressive_s5_rxdb` | **4 of 8** | 1.018 / 1.533 | 7 of 8 | 0.958 / 1.026 | **fails on Skai** (passes on Water) |

## What changed

| File | Change |
|---|---|
| `rts/src/Ai/AiProfile.cs` | New optional key `use_builder_safety` (`UseBuilderSafety`), parsed like `use_raid_exposure`, in the allowed-keys list; true without `use_raid_exposure` true is rejected. |
| `rts/src/Ai/AiBrain.cs` | `TryBuild`: after the site and the builder are chosen, before the unexplored-site walk and the build command, with the switch on: if `Exposed(site centre) > 0` or `PathExposed(builder position, site centre) > 0` (rule RX's helpers, its threat list and margin), nothing is emitted, the retry timer is put back as it was, `Refuse("builder_exposed")` and return false. |
| `rts/data/ai/aggressive_s5_rxdb.json` | The candidate: a copy of `aggressive_s5_rxdd` with the one key and a comment line above it; no `skirmish_difficulty` key. |
| Tests | BS-1 to BS-6 in `AiRaidDefenceTests.cs`, BS-7 in `AiProductionTests.cs`; the new ID added to the profile-list tests (`AiAirFloor`, `AiEarthAbility`, `AiFight`, `AiKiteCorrection`, `AiOpening`, `AiVariety`) and to the "which profiles have this key" checks of RX-9 and DD-5; `builder_exposed` added to the known codes of the trace test. |

No new number. Nothing under `rts/src/Sim`, `rts/src/Game`, `rts/data/tuning` or the harness changed; no existing profile file changed. Not built, as instructed: recalling a builder already walking, choosing another builder, choosing another site.

**What the callers do with `false` (checked before building the rule).** `TryBuild` returns false for many reasons already (`no_builder`, `no_site`, `money_short`, `retry_wait` and so on); no caller treats false as "done":

- the build-order loop (`StructuresStep`, supply buildings, producers, tech, abilities) ignores the value and tries again at the next think; the strict build order simply waits (it already waits on `no_site` or `money_short`);
- rule E (depot): false only skips setting the economy note; rule SD (`BuildDefence`): a refusal is written as the drop-off's note and the loop ends for this think, as for any other refusal after the call (`money_short`, `no_supply`); walls: false adds no wall spend; SD-4 reads `_defenceOrdered` (stays false).
- **One thing I had to guard.** `TryBuild` writes the retry timer (`LastBuildAttemptTick`, 5 s, `build_retry_seconds`) before it searches the site, and keeps it for `no_site`, `command_refused` and the unexplored-site walk. A `builder_exposed` refusal placed after that line would have delayed the next attempt by 5 s for the same structure, which `no_builder` does not (it returns before the timer is written). The rule therefore restores the timer entry to what it was (or removes it) before it refuses. Test BS-1 checks that no entry is left behind and BS-3 that the very next think orders the build once the raiders have gone. No other memory is written (no money is paid, no builder or site is reserved).
- The exposure check is placed before the "site unexplored, send the builder to look" walk, so an exposed unexplored site is not walked to either.

**Switch off is byte-identical.** (1) `Bs7_...` (`AiProductionTests`): `aggressive_s5` with the key written `false` ends the 4000-tick game in `5865c21561f4eb86` (the pinned hash), and `aggressive_s5_rxdd` with the key false plays exactly the game of `aggressive_s5_rxdd`; `aggressive_s5_rxdb` plays the same game twice. (2) The seed-1234 `aggressive_s5_rxdd` raid traces, Skai and Water, are byte-identical to the traces of the previous experiment (`cmp`, both identical). (3) No existing profile file changed.

## Tests

| ID | What it shows |
|---|---|
| BS-1 (a) | One worker, three raiders at (24.5, 9.5), site near (22.5, 7.5), reach 5 (Windrunner range 4 plus margin 1): no build, the note is `builder_exposed`, no retry timer left behind. |
| BS-2 (b) | The worker at (33.5, 7.5), the raiders at (28.5, 7.5) between it and the site (site 6 tiles from the raiders, checked by the test from the unsafe profile's own site): the same refusal, so the path check alone stops it. |
| BS-3 (c) | After the first refused think the raiders are sent out of sight and 400 ticks pass: the next think orders the tower (`ordered_cap_exempt`). |
| BS-4 (d) | Switch off: the tower is ordered in the scenes of BS-1 and BS-2. |
| BS-5 (e) | Absent means off; true without `use_raid_exposure` is rejected (message names the key); no shipped profile but `aggressive_s5_rxdb` has the key. |
| BS-6 (f) | The candidate loads and differs from `aggressive_s5_rxdd` only in the id and the one key. |
| BS-7 | The hash proof above. |

## Measurements

Commands from the repository root after `dotnet build rts/RtsGame.sln -c Release`; `H4` is a copy of the harness built from this branch (kept outside the repository). Arms: `rxdd` = `aggressive_s5_rxdd`, `rxdb` = `aggressive_s5_rxdb`.

### a. Trace, seed 1234

```bash
for p in aggressive_s5_rxdd aggressive_s5_rxdb; do for f in skai water; do
  dotnet $H4 --data rts/data --response --profile $p --only response_worker_raid_$f.json --raid-trace $S/b4/t1234/t_${p}_$f.jsonl
done; done
```

Same definitions as the previous report (reasons are per think at the raided depot 31 at (27.5, 13.5) from 120 s to the first defence order near it, or to 330 s when there is none).

| Measure | Skai `rxdd` | Skai `rxdb` | Water `rxdd` | Water `rxdb` |
|---|---|---|---|---|
| Harness check (defence / worst wave) | pass / 3 | **fail** / 1 | pass / 1 | pass / 0 |
| Defence near depot 31: ordered / finished | none ever (orders at 128.5 and 139.5 s, both builders killed) | none, nothing ordered at depot 31 | 130.5 s / 156.1 s | 282.5 s (at depot 81) / 304.95 s, 5 tiles from depot 31 |
| Reasons at depot 31 | `money_short` 20, `defence_under_construction` 16, `retry_wait` 4, exempt order 2 | `money_short` 37, `builder_exposed` 3 | `money_short` 19, exempt order 1 | `money_short` 50, `builder_exposed` 3 |
| Builders killed | 3 (131.3, 146.1, 201.6 s) | 0 | 0 | 0 |
| Worker deaths, wave 1 / wave 2 | 5 / 3 | 2 / 1 | 1 / 0 | 0 / 0 |
| Idle worker-seconds, wave 1 / wave 2 | 54.8 / 200.6 | 30.9 / 44.2 | 18.1 / 36.2 | 56.6 / 60.7 |
| Income after wave 1 / wave 2 | 875 / 425 | 890 / 460 | 1035 / 915 | 900 / 725 |
| Defences / army supply at 330 s | 2 / 4 | 1 / 9 | 3 / 7 | 2 / 13 |

In all four games `money_short` is the leading reason at the depot; `builder_exposed` appears on few thinks at the raided depot in these games (8 notes on Skai and 19 on Water over all drop-offs) because the harness note is written only by rule SD. The Skai `rxdb` game shows the trade: no builder lost, fewer deaths, but no defence near the depot, so the check fails.


### b. The step 2 gate on fresh seeds (three arms)

**Seeds.** Base seed `B` = **3951846027715**, `--seeds 8 --seed B`, games 0 to 7, scripts `response_worker_raid_skai` and `response_worker_raid_water`, `prototype_1v1`. Freshness check (the checker of the earlier reports, rerun): every integer of 4 or more digits on any "seed" line under `rts/docs`, `rts/tools`, `rts/tests` and `rts/data/ai_eval.json` (27,145 numbers, **including 7105284639182 and 8836402715593**; `B` itself is left out of the spent set because earlier reports name it as an unused candidate), plus the three never-to-use seeds, each used as a base for games 0 to 71 of the four raid scripts and all 16 matchups on two maps, and as a literal: 33,951,975 distinct seeds. **0 of the 440 derived seeds of `B` collide** (416 distinct; the repeats are my double listing of two cells), and `B` is not a spent seed. The 40 derived seeds of the gate and the ladder equal the harness records'. Each arm's 8 games per faction have 8 distinct state hashes (distinct at metric level: Skai 6 / 7 / 6, Water 7 / 8 / 7 for control / `rxdd` / `rxdb`).

```bash
dotnet $H4 --data rts/data --response --profile <aggressive_s5|aggressive_s5_rxdd|aggressive_s5_rxdb> --seeds 8 --seed 3951846027715 --jobs 3 --only response_worker_raid_<skai|water>.json --out <file>
# plus 48 single runs with --raid-trace on data copies whose script seed is the derived seed; their check lines match the seeded runs (0 mismatches of 48)
```

Per game (control / `rxdd` / `rxdb`):

**Skai** (control / `rxdd` / `rxdb`)

| g | Worst-wave losses | Defence nearby | Both checks | Idle worker-s | Income after wave 1 | Income after wave 2 | Defences at 330 s | Army supply at 330 s | Builders killed |
|---|---|---|---|---|---|---|---|---|---|
| 0 | 3 / 1 / 0 | yes / yes / yes | pass / pass / pass | 0.5 / 27.85 / 14.9 | 980 / 1120 / 1100 | 520 / 895 / 895 | 1 / 3 / 2 | 5 / 20 / 16 | 0 / 1 / 0 |
| 1 | 4 / 3 / 1 | no / yes / no | fail(dl) / pass / fail(d) | 10.35 / 229.45 / 158.45 | 965 / 875 / 890 | 450 / 550 / 485 | 1 / 2 / 1 | 0 / 4 / 6 | 0 / 3 / 0 |
| 2 | 5 / 1 / 0 | no / yes / yes | fail(dl) / pass / pass | 0.4 / 62.8 / 60.35 | 990 / 1275 / 1130 | 450 / 895 / 950 | 0 / 3 / 3 | 3 / 19 / 17 | 0 / 1 / 0 |
| 3 | 6 / 1 / 1 | yes / yes / yes | fail(l) / pass / pass | 5.0 / 79.9 / 126.35 | 995 / 1185 / 1455 | 445 / 970 / 1020 | 1 / 3 / 3 | 1 / 26 / 31 | 0 / 1 / 0 |
| 4 | 6 / 1 / 1 | yes / yes / yes | fail(l) / pass / pass | 0.5 / 86.65 / 126.35 | 995 / 1185 / 1455 | 445 / 965 / 1020 | 1 / 3 / 3 | 1 / 25 / 31 | 0 / 1 / 0 |
| 5 | 2 / 1 / 1 | no / yes / no | fail(d) / pass / fail(d) | 0.45 / 143.45 / 97.65 | 1060 / 935 / 905 | 445 / 470 / 455 | 1 / 2 / 1 | 0 / 2 / 4 | 0 / 0 / 0 |
| 6 | 4 / 3 / 1 | no / yes / no | fail(dl) / pass / fail(d) | 10.35 / 255.3 / 75.0 | 965 / 875 / 890 | 450 / 425 / 460 | 1 / 2 / 1 | 1 / 4 / 9 | 0 / 3 / 0 |
| 7 | 4 / 3 / 1 | no / yes / no | fail(dl) / pass / fail(d) | 10.35 / 255.3 / 75.0 | 965 / 875 / 890 | 450 / 425 / 460 | 1 / 2 / 1 | 1 / 4 / 9 | 0 / 3 / 0 |

**Water** (control / `rxdd` / `rxdb`)

| g | Worst-wave losses | Defence nearby | Both checks | Idle worker-s | Income after wave 1 | Income after wave 2 | Defences at 330 s | Army supply at 330 s | Builders killed |
|---|---|---|---|---|---|---|---|---|---|
| 0 | 3 / 1 / 1 | no / yes / yes | fail(d) / pass / pass | 0.5 / 46.25 / 89.2 | 1150 / 995 / 1280 | 835 / 870 / 870 | 1 / 3 / 2 | 26 / 24 / 26 | 0 / 1 / 0 |
| 1 | 3 / 1 / 1 | yes / yes / yes | pass / pass / pass | 0.5 / 21.65 / 124.4 | 1175 / 990 / 1280 | 835 / 780 / 880 | 2 / 2 / 2 | 27 / 28 / 26 | 0 / 1 / 0 |
| 2 | 2 / 2 / 1 | no / yes / yes | fail(d) / pass / pass | 5.8 / 68.85 / 43.7 | 1135 / 1090 / 1095 | 865 / 870 / 980 | 1 / 3 / 3 | 17 / 20 / 18 | 0 / 0 / 0 |
| 3 | 2 / 2 / 1 | no / yes / yes | fail(d) / pass / pass | 7.0 / 63.8 / 43.2 | 1135 / 1090 / 1095 | 840 / 855 / 925 | 1 / 3 / 3 | 13 / 22 / 12 | 0 / 0 / 0 |
| 4 | 2 / 2 / 1 | no / yes / yes | fail(d) / pass / pass | 5.8 / 78.4 / 43.7 | 1135 / 1090 / 1095 | 865 / 835 / 980 | 1 / 2 / 3 | 19 / 22 / 18 | 0 / 1 / 0 |
| 5 | 3 / 2 / 2 | no / yes / yes | fail(d) / pass / pass | 0.5 / 45.7 / 51.3 | 1225 / 1050 / 950 | 875 / 840 / 590 | 2 / 2 / 2 | 28 / 29 / 24 | 0 / 1 / 0 |
| 6 | 3 / 1 / 1 | no / yes / yes | fail(d) / pass / pass | 0.5 / 53.95 / 56.0 | 1195 / 965 / 1270 | 865 / 870 / 865 | 2 / 3 / 2 | 28 / 15 / 25 | 1 / 1 / 0 |
| 7 | 4 / 1 / 2 | no / yes / no | fail(dl) / pass / fail(d) | 20.2 / 42.4 / 115.2 | 895 / 1115 / 900 | 795 / 845 / 480 | 1 / 3 / 1 | 19 / 17 / 9 | 1 / 0 / 2 |

**Gate** (the plan's proposal: both raid checks on at least 6 of 8 per faction, median common income in the minute after each wave at least 0.90 of the control's; deaths, idle time and income reported separately)

| | Skai: control / `rxdd` / `rxdb` | Water: control / `rxdd` / `rxdb` |
|---|---|---|
| Both checks pass (of 8) | 1 / **8** / **4** | 1 / **8** / **7** |
| Loss check alone | 2 / 8 / 8 | 7 / 8 / 8 |
| Defence-nearby check alone | 3 / 8 / **4** | 1 / 8 / 7 |
| Median worst-wave losses | 4 / 1 / 1 | 3 / 1.5 / 1 |
| Total worker deaths in 8 games | 110 / 38 / 14 | 76 / 27 / 16 |
| Paired on worst-wave losses (better / worse / equal) | n/a / 8 / 0 / 0 / 8 / 0 / 0 | n/a / 5 / 0 / 3 / 8 / 0 / 0 |
| Median idle worker-seconds | 2.75 / 115.1 / 86.3 | 3.15 / 50.1 / 53.65 |
| Income after wave 1, median (candidate / control) | 985 / 1027.5 (1.043) / 1002.5 (1.018) | 1142.5 / 1070 (0.937) / 1095 (0.958) |
| Income after wave 2 (30 s window), median | 450 / 722.5 (1.606) / 690 (1.533) | 852.5 / 850 (0.997) / 875 (1.026) |
| Own static defences at 330 s, median (sum of 8) | 1 (7) / 2.5 (20) / 1.5 (15) | 1 (11) / 3 (21) / 2 (18) |
| Army supply at 330 s, median (sum of 8) | 1 (12) / 11.5 (104) / 12.5 (123) | 22.5 (177) / 22 (177) / 21 (158) |
| **Builders killed** (workers with a build order) | 0 / 13 / **0** | 2 / 5 / **2** |
| Orders placed with the exemption (games with one) | 0 / 29 (8) / 9 (5) | 0 / 22 (8) / 13 (7) |
| `builder_exposed` notes of rule SD (thinks) | 0 / 0 / 130 | 0 / 0 / 249 |
| **Gate** | fail / **pass** / **FAIL (4 of 8)** | fail / **pass** / **pass** (7 of 8, income 0.958 and 1.026) |

What this says.

- **The rule does its job on the builder:** no builder killed on Skai (13 for `rxdd`), and worker deaths drop again (Skai 38 to 14, Water 27 to 16), the lowest of any arm so far. Worst-wave losses are at most 1 in the median on both factions.
- **It costs the defence.** The defence-nearby check falls from 8 of 8 to 4 of 8 on Skai and from 8 of 8 to 7 of 8 on Water: while the raiders are in reach of the depot the tower is not placed, and the check at 330 s asks for a tower (in any state) near the drop-off that stands nearest the spawn. Rule SD ordered with the exemption in 5 of 8 Skai games (9 orders; `rxdd` 29 in 8), and the 130 `builder_exposed` thinks on Skai are the games where it waited. Income is not the cost: after wave 1 it is 1.018 and 0.958 of the control's.
- **Verdict.** `aggressive_s5_rxdb`: **fails the gate on Skai (4 of 8, bar 6)**, passes Water (7 of 8). `aggressive_s5_rxdd` on the same seeds passes both factions, the control fails both. The gate is a 6 of 8 bar on one sample: `rxdb` at 4 of 8 on Skai cannot be told from 50%, `rxdd` at 8 of 8 from 90%.
- **Not shown:** that safer builders win games (see the ladder), or why the tower is missing in each failing Skai game (only the seed-1234 trace was read: there the depot's notes are `money_short` 37 and `builder_exposed` 3 and no order was placed at all).

### c. Response suite, seed 1234

`dotnet $H4 --data rts/data --response --profile aggressive_s5_rxdb` (the columns for `aggressive_s5` and `aggressive_s5_rxdd` are the previous report's, re-checked: the same lines).

| Scenario | `aggressive_s5` | `aggressive_s5_rxdd` | `aggressive_s5_rxdb` |
|---|---|---|---|
| roc_rush_skai / water | PASS / PASS | PASS / PASS | PASS (16 AA) / PASS (4) |
| mass_pummeler_skai / water | FAIL / FAIL | FAIL / FAIL | FAIL (-0.102) / FAIL (-0.008) |
| mass_windrunner_skai / water | PASS / PASS | PASS / PASS | PASS (1.600) / PASS (2.036) |
| worker_raid_skai | FAIL | PASS | **FAIL** (no defence, 1 lost) |
| worker_raid_water | PASS | PASS | PASS (0 lost) |
| turtle_skai / water | FAIL / PASS | FAIL / PASS | FAIL (45) / PASS (12) |
| Total | 6 of 10 | 7 of 10 | 6 of 10 |

Against `aggressive_s5`: no flip. Against `aggressive_s5_rxdd`: one flip from pass to fail, `worker_raid_skai` (the defence check, as in the gate), none the other way.

### d. Ladder, information only

```bash
dotnet $H4 --data rts/data --ladder --profile-a aggressive_s5 --profile-b aggressive_s5_rxdb --games 12 --maps prototype_1v1 --matchups skai_vs_skai,water_vs_water --seed 3951846027715 --jobs 3 --out $S/b4/ladder
```

| Cell | Games | `rxdb` wins | Median end tick (seconds) |
|---|---:|---:|---|
| Skai mirror | 12 | 7 | 10461.5 (523.1 s) |
| Water mirror | 12 | 6 | 12708 (635.4 s) |
| All | 24 | **13** | 12219.5 (611.0 s) |

Harness: `LADDER ... wins=13 fraction=0.542 distinct=24 ... bar=0.650 FAIL`; `EFFECT ... advantage=+4.2 interval=[-17.2,+24.5] p=0.8388 mde=28.6 verdict=NO_MEASURABLE_EFFECT`. No measurable effect in ordinary games. From the `--trace` of the same 24 games (game seed, end tick and state hash equal the ladder records' in all 24): the candidate lost **262 workers** in all (median 7 per game) against the baseline's 436 (median 13.5) in the same games, and completed a median of 23 structures against 21.5 (static defences completed: median 5 and 5). Builders killed alone cannot be had from the trace (its loss list does not say what a worker was doing); the gate columns above are the builder numbers.

## Not checked

- Whether placing the tower after the raid (a retry once the exposure ends) would pass the defence check; with the rule as specified, a refused order is simply retried at later thinks. Not redesigned, as instructed.
- A second fresh seed set for `rxdb` (the gate failed, so it was not run), and `rxdb` against `rxdd` paired on the same seeds beyond the table above.
- Builder safety without `use_raided_depot_defence` (the key needs only `use_raid_exposure`; the candidate has both, no other combination was run) and a different margin than 4 (the candidate uses `aggressive_s5_rx`'s).
- Earth and Fire; the Unity side (hidden profile).
- Builders killed per ladder game (not in the trace); the effect on the non-defence buildings (roosts, depots, producers): the rule applies to them too, the `builder_exposed` notes are only written for rule SD's own orders, so the number of refused non-defence builds is not known.
- The full suite as one pass (not asked); the tests that were run are listed below.

## Recommendation

- **`aggressive_s5_rxdb`: drop as a profile; keep the switch in code (default off).** It meets its own aim (no builder killed on Skai, the fewest worker deaths of any arm), but fails the Skai gate (4 of 8) because the tower is not built while the raid stands, the defence check at 330 s then fails, and in ordinary games it does nothing measurable (13 of 24). If the aim is fewer builder deaths at no loss of the tower, the specified "refuse and retry" is not enough; that is a redesign (wait for the raid to end and place the tower at once, or choose a safe site or builder), which the brief put out of scope.
- **`aggressive_s5_rxdd` stands on its own record:** 8 of 8 and 8 of 8 on both checks on these third seeds with income at 0.937 or better, and 46 of 48 over three sets; its open items are the idle time and the builder losses that this experiment tried to remove.

## Tests run

Build: `dotnet build rts/RtsGame.sln -c Release`: 0 warnings, 0 errors. Not the full suite (not asked). Run on commit `2416a9d` (all code and profiles; this report was added after): `dotnet test rts/tests/Sim.Tests -c Release --filter "FullyQualifiedName~Sim.Tests.Ai|FullyQualifiedName~Sim.Tests.Harness|FullyQualifiedName~RecastIntegrationTests"`: the whole Ai namespace plus the harness tests (which read `RaidTrace.cs`/`GameTrace.cs` and the profiles) plus the Earth recast integration test (it uses the trace): **748 passed, 0 failed** (1 h 37 m). Rts.Replay.Tests, Rts.Net.Tests and the other namespaces were not run (no file they read changed). New tests: BS-1 to BS-6 in `AiRaidDefenceTests`, BS-7 in `AiProductionTests`; edited: the profile lists named above, RX-9 and DD-5 (one expectation each), the known-codes list of `ShortRaid_WritesDefenceRefusalLines`. No pinned hash was edited.
