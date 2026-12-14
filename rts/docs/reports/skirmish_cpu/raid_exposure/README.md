<!-- rts/docs/reports/skirmish_cpu/raid_exposure/README.md: exposure-scoped evacuation ("RX") experiment of skirmish CPU plan step 2: phase 0 finding, the rule, trace, gate, side-effect checks. -->
# Exposure-scoped evacuation: the second behaviour experiment of plan step 2

[Plan, step 2](../PLAN.md) · [Evidence: raid_trace](../raid_trace/README.md) · [First experiment: raid_sight](../raid_sight/README.md) · Branch `review/raid-exposure` · Nothing was tuned after seeing results. The arms, the margin (4 tiles) and the order budget (12) were fixed before any run. Nulls are reported as nulls.

## Result in one paragraph

The rule does what it was built to do on workers' lives: on 8 fresh seeds per faction the candidate `aggressive_s5_rx` loses 23 workers in total on Skai (the unchanged CPU loses 121) and 18 on Water (85), and the existing worker-loss check passes on 16 of 16 games (control: 0 of 8 on Skai, 7 of 8 on Water). It still **fails the plan's gate**: the second raid check ("a tower stands near the raided base by 330 s") is not touched by evacuation and passes on the same 4 of 8 Skai and 1 of 8 Water games as the control, so both checks together pass on 4 of 8 (Skai) and 1 of 8 (Water); and median income in the minute after wave 1 on Skai is 89.3% of the control, just under the 90% bar. The price is large: workers stand idle for a median 154 worker-seconds per game on Skai and 87 on Water (control 10 and 6), and the trace shows workers walking between two bases again and again (one worker was ordered 16 times; 28 "A to B to A" reversals in the traced game). In 24 ordinary mirror games `aggressive_s5_rx` wins 9 (the first experiment's candidates won 1 and 2), a result that cannot be told from even (p = 0.31). The arm with `use_raid_response` added (`aggressive_s5_rxr`) is worse than `rx` on every measure except the mirror ladder (10 of 24) and is not worth keeping.

## Phase 0: why the copy with only `use_raid_workers` won 2 of 24

**What was measured.** The 24 ladder games of the first experiment (12 Skai mirror, 12 Water mirror, base seed 5290317746113) were replayed with `--trace`, which prints both players' state every 30 s in the same game: `aggressive_s5` against `aggressive_s5_wk` (a copy with only `use_raid_workers` true; scratch copy of the data from the first experiment). Seeds and seat order were taken from the ladder's own records and the printed game seeds match. No harness change was needed. The numbers below are means over the games still running at that time (all 24 until 420 s, 21 at 480 s).

```bash
H=rts/build/bin/Rts.Tools.BalanceHarness/Release/net8.0/Rts.Tools.BalanceHarness.dll
dotnet $H --data <scratch>/raid_sight/w2 --trace --map prototype_1v1 --matchup <skai_vs_skai|water_vs_water> --profile-a <profile in seat 0> --profile-b <profile in seat 1> --seed 5290317746113 --game <0..11> --out <file>
```

| Time (s) | Workers, `aggressive_s5` / copy | Common income in the last 30 s | Idle workers | Supply used |
|---|---|---|---|---|
| 60 | 8.0 / 8.0 | 298 / 299 | 0.29 / 0.42 | 9.5 / 9.5 |
| 120 | 12.5 / 12.3 | 476 / 477 | 0.25 / 0.08 | 17.6 / 18.0 |
| 240 | 20.6 / 20.7 | 785 / 812 | 0.67 / 0.54 | 47.9 / 49.4 |
| 360 | 26.1 / 26.8 | 1132 / 1103 | 0.33 / 0.46 | 73.2 / 72.3 |
| 420 | 26.2 / 27.2 | 965 / 1012 | 0.67 / 0.38 | 82.0 / 82.2 |
| 480 | 25.2 / 23.6 | 842 / 762 | 0.38 / 1.00 | 82.2 / 70.8 |

Water games alone: from 360 s the copy is behind (income 1179 / 1066, supply 78.1 / 73.0 at 360 s; 1062 / 1009 and 89.8 / 82.2 at 420 s). Skai games alone: the copy is slightly ahead until 420 s, then behind at 480 s (workers 23.7 / 22.3, income 766 / 716, supply 76.4 / 67.4; 9 games still running).

Cumulative losses over all 24 games (sum), baseline / copy:

| To time (s) | Workers lost | Army units lost |
|---|---|---|
| 240 | 20 / 10 | 110 / 113 |
| 360 | 76 / 64 | 489 / 514 |
| 480 | 223 / 209 | 1219 / 1233 |
| 600 | 337 / 368 | 1619 / 1615 |

**Finding.** The copy is not behind in income, worker count, idle time or army supply for the first 7 minutes, and it loses fewer workers early (10 against 20 by 240 s). It falls behind only in the last third of the game (Water from about 360 s, Skai from about 450 s), in the same minutes in which the decisive fights happen; the supply gap at 480 s is partly a selection effect (games the copy has already lost end earlier, so the surviving samples are the ones it is winning). The existing metrics therefore **do not show an economic cause** for 2 of 24; they show an even game until the final fights are decided. I did not add a harness counter: the question that remains (what the evacuation rules do to the fights themselves, for example workers idle at home when the attack comes) needs per-fight state that no existing metric holds. This phase was kept small on purpose.

## What changed

| File | Change |
|---|---|
| `rts/src/Ai/AiProfile.cs` | Three optional keys, parsed like `use_raid_sight_warning` and added to the allowed-keys list: `use_raid_exposure` (bool, absent = false), `raid_exposure_margin_tiles` (Fix64, 0 to 20, absent = 0), `raid_exposure_max_commands_per_think` (int, 1 to 50, absent = 12). A profile with both `use_raid_exposure` and `use_raid_workers` true is rejected. Properties `UseRaidExposure`, `RaidExposureMarginTiles`, `RaidExposureMaxCommandsPerThink`. |
| `rts/src/Ai/AiBrainExposure.cs` (new) | `RxThreats`, `Exposed`, `PathExposed`, `IsExposedField`, `PathBlocked`, `EvacuateExposed`, `Consider` (partial of `AiBrain.Turn`). |
| `rts/src/Ai/AiBrainRaids.cs` | `IsClosed` returns the exposure test when the switch is on (so `CapOf`, `NearestField` and the two uses in the worker target all follow it). |
| `rts/src/Ai/AiBrain.cs` | `Gather()` calls `EvacuateExposed` after `EvacuateClosedFields`; the idle assignment and `Rebalance` skip a worker whose straight way to the chosen field crosses a threat's reach (`PathBlocked`). |
| `rts/src/Ai/AiMemory.cs` | `ExposureScanTick` (tick of the last evacuation pass; not hashed): "hit since the last think" means a damage report newer than it. |
| `rts/data/ai/aggressive_s5_rx.json`, `aggressive_s5_rxr.json` | The two arms: `aggressive_s5` without `skirmish_difficulty`, plus `use_raid_exposure` true, margin 4, budget 12; `rxr` also has `use_raid_response` true. |
| Tests | `AiRaidDefenceTests` RX-1 to RX-7, RX-9, RX-10; `AiProductionTests` RX-8 and the `Off1` list; the six profile-list tests list the two new IDs. |

Nothing under `rts/src/Sim`, `rts/src/Game` or `rts/data/tuning` changed. A profile without the keys never reaches the new code (`UseRaidExposure` false: `IsClosed` falls through to the old test, `EvacuateExposed` and `PathBlocked` are not called), so every existing pinned hash is untouched; RX-8 and RX-10 check this (same 4000-tick game, same hash, with the keys absent and with them written as off).

**The rule as built.** All from the AI's own view of this think (team vision, no memory).

1. A threat is a visible enemy `IsArmy` unit with a weapon; its reach is weapon range plus `raid_exposure_margin_tiles`. `exposed(p)` counts threats within reach of point p; `pathExposed(a, b)` counts threats within reach of the segment a to b (nearest point found as `a + (b - a) x t`, t = dot / length squared clamped to 0 to 1, in Fix64; no square root, no product of squared lengths, which could overflow). A zero-length segment gives `exposed(a)`.
2. A field is closed exactly while `exposed(field centre) > 0`; computed once per think. No radius, no lifetime, no raid memory.
3. Evacuation, at most 12 orders per think: own workers with no build order that gather and are exposed or on a closed field; workers with a damage report newer than the last pass first, then the others, each ascending ID. Each takes the candidate with the lowest key (exposed(destination), pathExposed(position, destination), squared distance, kind, index or ID) among stay (kind 0), open served fields below their cap (1), completed armed own structures and Rooted HQs as `Standable` points (2) and home (3). Stay wins with no order.
4. Idle workers (generic assignment and rebalancing) are not sent to a field whose straight way crosses a threat's reach; they stay put for this think. The generic code does re-task idle workers every think, so no "fled workers" memory was needed.

**Choices where the spec left room.** (a) The think is not tied to `RaidScanTick`: with only `use_raid_exposure` on, the raid scan does not run, so "since the last think" uses its own `ExposureScanTick`, set on every evacuation pass (also when no threat is visible). (b) A worker's own field is a candidate when it is open and below its cap, as written; a field at its cap (the usual case for a worker that already counts in it) is not. (c) With `use_raid_response` on (`rxr`) the old raid scan still runs and keeps its own raid memory for the army response; `IsClosed` ignores it. (d) Field centres are tile centres (x + 0.5, y + 0.5), as in the view. (e) Test RX-8 sits in `AiProductionTests` next to the first experiment's RSW-8 because the game-trace helper is private to that class.

**A defect of the rule, found in the traces, left in on purpose.** "Stay" is evaluated at the worker's current position, not at where its current order leads. A worker that walks to a safe field and passes through a threat's reach on the way has `exposed(position) > 0`, so at the next think any destination with exposure 0 beats staying, including a different field; it turns round, and the next think again. See the order counts below. Fixing it (judging "stay" by the exposure at the destination of the current order) would be a change of the rule, and the arms were fixed beforehand, so it is not done here.

## Measurements

All commands from the repository root after `dotnet build rts/RtsGame.sln -c Release -v q`; `H` is `rts/build/bin/Rts.Tools.BalanceHarness/Release/net8.0/Rts.Tools.BalanceHarness.dll`; `S` is the scratch folder (outside the repository).

### 1. The trace on seed 1234 (Skai raid scenario)

```bash
for p in aggressive_s5 aggressive_s5_rx aggressive_s5_rxr; do
  dotnet $H --data rts/data --response --profile $p --only response_worker_raid_skai.json --raid-trace $S/trace/t_$p.jsonl
done
```

`aggressive_s5` reproduces the earlier reports (13 deaths, worst wave 4, the same cause counts).

**First-death timeline, seconds of game time**

| Event | `aggressive_s5` | `aggressive_s5_rx` | `aggressive_s5_rxr` |
|---|---|---|---|
| Wave 1 spawns | 120.00 | 120.00 | 120.00 |
| First raider visible near a drop-off | 123.10 | 123.10 | 123.10 |
| First order sending workers elsewhere after that | 124.00: 1 worker (an ordinary re-gather, no raid rule is on) | 123.50: 2 workers to (30.5, 13.5), none in reach | 123.50: same |
| First hit on a worker | 124.65 (worker 36) | 125.35 (worker 32) | 125.35 (worker 32) |
| First worker death | 125.60 | none in wave 1 | none in wave 1 |
| Defender in weapon range of a raider | 128.70 | 128.20 | 147.45 |
| Deaths in wave 1 | 9 | 0 | 0 |
| Wave 2: first order after raiders seen | 271.0, 1 worker | 240.00: 3 workers move to the HQ (12.5, 12.5), all 3 already in reach | 240.50: 1 worker to the HQ |
| Wave 2: first hit / first death | 289.00 / 289.60 | 301.40 / 319.65 | 240.65 / 259.75 |
| Deaths in wave 2 | 4 | 1 | 9 |

**Deaths by cause** (same rules as the earlier reports) and **orders**

| Variant | Deaths | Never ordered away (defender in range) | Left too late | Crossed the raiders | Other | Worst wave |
|---|---:|---:|---:|---:|---:|---:|
| `aggressive_s5` | 13 | 6 (4) | 0 | 5 | 2 | 4 |
| `aggressive_s5_rx` | 1 | 0 | 0 | 0 | 1 | 0 |
| `aggressive_s5_rxr` | 9 | 0 | 0 | 0 | 9 | 2 |

| Variant | Worker-orders in the trace | Workers ordered | Most orders for one worker | A to B to A reversals | Re-orders of a worker within 5 s | Idle worker-s, wave 1 / wave 2 | Common income 60 s before / during / after, wave 1 | Same, wave 2 |
|---|---:|---:|---:|---:|---:|---|---|---|
| `aggressive_s5` | 9 | 8 | 2 | 0 | 0 | 10.2 / 0.15 | 850 / 940 / 965 | 965 / 890 / 450 |
| `aggressive_s5_rx` | 114 | 19 | 16 | 28 | 38 | 67.05 / 269.6 | 850 / 855 / 715 | 715 / 810 / 400 |
| `aggressive_s5_rxr` | 331 | 20 | 44 | 217 | 262 | 107.1 / 249.9 | 850 / 800 / 645 | 645 / 585 / 470 |

Reading: no worker in `rx` or `rxr` is lost in wave 1 (the first experiment's best candidate lost none either, but then lost 7 in wave 2). The trace counts every order that sends workers elsewhere, including ordinary re-gather orders, so the control's 9 is its baseline. The order counts of the candidates are the defect described above: in `rxr`, worker 43 alternated between fields (7.5, 10.5) and (30.5, 13.5), two bases 23 tiles apart, every 0.5 to 1 s from 261 s to past 276 s. Wave 2 of `rxr` is also where its nine deaths are, all "other" (ordered with a clear line, died later). The wave-2 "after" window is only 30 s long.

### 2. The gate on fresh seeds

**Seeds.** Base seed B = 4417268905531, `--seeds 8 --seed B`, games 0 to 7, scripts `response_worker_raid_skai` and `response_worker_raid_water`, map `prototype_1v1`. Freshness: I took every integer of 4 or more digits on any line mentioning "seed" under `rts/docs`, `rts/tools`, `rts/tests` and `ai_eval.json` (27,116 numbers, now including the first experiment's report), added the 22 base seeds the task named (spent ones, and 20261128, 20261219, 20261223 as never to use), derived games 0 to 71 of the two raid scripts, the Earth and Fire raid script names and the four ladder cells (`skai_vs_skai`, `water_vs_water`, `skai_vs_water`, `water_vs_skai`) from each as a base, and added every raw number as a literal seed: 7.56 million seeds. None of the 80 seeds derived from B (16 raid games, 48 ladder games, 16 for the unbuilt Earth and Fire scripts) is among them. Script: `$S/seeds2.py` (a copy of the first experiment's checker with the extra cells).

```bash
dotnet $H --data rts/data --response --profile <aggressive_s5|aggressive_s5_rx|aggressive_s5_rxr> --seeds 8 --seed 4417268905531 --jobs 1 --only response_worker_raid_<skai|water>.json --out <file>
```

The idle, income and order columns come from 48 single runs with `--raid-trace` on scratch data copies in which only the script's `seed` line was replaced by the derived seed (as in the first experiment). Their RESPONSE lines (check results and worst-wave losses) match the seeded runs for all 48 games.

Reading the tables: "checks" are both raid checks (`d` = no defence near the raided base, `l` = more than 3 workers lost in a wave). Idle = worker-seconds idle in the two wave windows added. Income = common income in the 60 s after wave 1 / the 30 s that remain after wave 2. Worker-orders = orders that send workers elsewhere, counted per worker.

**Skai** (s5 = control `aggressive_s5`)

| g | Worst-wave losses s5 / rx / rxr | Defence nearby s5 / rx / rxr | Both checks s5 / rx / rxr | Idle worker-s s5 / rx / rxr | Income after wave 1, s5 / rx / rxr | Income after wave 2, s5 / rx / rxr | Worker-orders s5 / rx / rxr |
|---|---|---|---|---|---|---|---|
| 0 | 4 / 0 / 2 | no / no / no | fail(dl) / fail(d) / fail(d) | 10.35 / 336.65 / 357.0 | 965 / 715 / 645 | 450 / 400 / 470 | 9 / 114 / 331 |
| 1 | 6 / 1 / 3 | yes / yes / no | fail(l) / **pass** / fail(d) | 10.5 / 109.55 / 64.4 | 995 / 1385 / 885 | 445 / 1020 / 570 | 9 / 32 / 76 |
| 2 | 4 / 2 / 2 | no / no / no | fail(dl) / fail(d) / fail(d) | 10.35 / 283.1 / 357.0 | 965 / 710 / 645 | 450 / 440 / 470 | 8 / 302 / 331 |
| 3 | 6 / 1 / 1 | yes / yes / no | fail(l) / **pass** / fail(d) | 22.5 / 118.05 / 40.4 | 995 / 1385 / 885 | 435 / 945 / 645 | 9 / 35 / 56 |
| 4 | 4 / 2 / 2 | no / no / no | fail(dl) / fail(d) / fail(d) | 10.35 / 283.1 / 357.0 | 965 / 710 / 645 | 450 / 425 / 470 | 8 / 302 / 331 |
| 5 | 6 / 1 / 3 | yes / yes / no | fail(l) / **pass** / fail(d) | 5.0 / 101.55 / 64.4 | 995 / 1385 / 885 | 445 / 935 / 575 | 8 / 31 / 76 |
| 6 | 4 / 1 / 2 | yes / yes / no | fail(l) / **pass** / fail(d) | 10.9 / 190.1 / 100.15 | 980 / 670 / 915 | 440 / 355 / 715 | 9 / 104 / 86 |
| 7 | 5 / 1 / 3 | no / no / no | fail(dl) / fail(d) / fail(d) | 0.4 / 64.65 / 215.6 | 990 / 1045 / 900 | 450 / 530 / 485 | 6 / 38 / 93 |

**Water**

| g | Worst-wave losses s5 / rx / rxr | Defence nearby s5 / rx / rxr | Both checks s5 / rx / rxr | Idle worker-s s5 / rx / rxr | Income after wave 1, s5 / rx / rxr | Income after wave 2, s5 / rx / rxr | Worker-orders s5 / rx / rxr |
|---|---|---|---|---|---|---|---|
| 0 | 2 / 1 / 2 | no / no / no | fail(d) / fail(d) / fail(d) | 5.8 / 172.7 / 77.1 | 1135 / 1225 / 985 | 865 / 785 / 595 | 10 / 46 / 47 |
| 1 | 2 / 1 / 2 | no / no / no | fail(d) / fail(d) / fail(d) | 0.5 / 86.75 / 75.0 | 1135 / 1225 / 985 | 870 / 860 / 625 | 10 / 22 / 31 |
| 2 | 2 / 1 / 2 | no / no / no | fail(d) / fail(d) / fail(d) | 7.0 / 87.2 / 75.0 | 1135 / 1225 / 985 | 840 / 875 / 625 | 11 / 26 / 31 |
| 3 | 3 / 1 / 2 | no / no / yes | fail(d) / fail(d) / **pass** | 0.5 / 22.5 / 39.0 | 1175 / 1005 / 905 | 850 / 820 / 860 | 9 / 9 / 22 |
| 4 | 6 / 1 / 6 | yes / yes / no | fail(l) / **pass** / fail(dl) | 9.25 / 287.05 / 139.65 | 985 / 780 / 800 | 445 / 305 / 410 | 13 / 49 / 82 |
| 5 | 2 / 3 / 4 | no / no / no | fail(d) / fail(d) / fail(dl) | 7.0 / 214.0 / 115.6 | 1185 / 1285 / 890 | 870 / 770 / 605 | 9 / 203 / 179 |
| 6 | 2 / 1 / 2 | no / no / no | fail(d) / fail(d) / fail(d) | 5.8 / 86.75 / 75.0 | 1135 / 1225 / 985 | 860 / 860 / 610 | 10 / 22 / 31 |
| 7 | 2 / 1 / 2 | no / no / no | fail(d) / fail(d) / fail(d) | 7.0 / 87.2 / 75.0 | 1135 / 1225 / 985 | 840 / 875 / 625 | 11 / 26 / 31 |

Distinct games at metric level (same worst loss, defence result, idle time and income): Skai control 6 of 8, `rx` 8 of 8, `rxr` 6 of 8; Water control 7, `rx` 6, `rxr` 6 of 8. Their state hashes differ, so all 8 per arm are 8 simulations; the seed only changes the opening draw. Within one arm, repeated rows (for example Water games 1 and 6 of `rx`) are the same behaviour.

**Gate** (the plan's proposal, unchanged: both raid checks pass on at least 6 of 8 seeds per faction, and median common income in the minute after each wave at least 90% of the unchanged CPU on matched seeds)

| | Skai | Water |
|---|---|---|
| Both checks pass: control / `rx` / `rxr` | 0 / 4 / 0 of 8 | 0 / 1 / 1 of 8 |
| Loss check alone: control / `rx` / `rxr` | 0 / 8 / 8 of 8 | 7 / 8 / 6 of 8 |
| Defence-nearby check alone: control / `rx` / `rxr` | 4 / 4 / 0 of 8 | 1 / 1 / 1 of 8 |
| Median worst-wave losses: control / `rx` / `rxr` | 4.5 / 1 / 2 | 2 / 1 / 2 |
| Total worker deaths in the 8 games: control / `rx` / `rxr` | 121 / 23 / 58 | 85 / 18 / 27 |
| Paired on worst-wave losses (better / worse / equal), `rx` | 8 / 0 / 0 | 7 / 1 / 0 |
| Paired on worst-wave losses (better / worse / equal), `rxr` | 8 / 0 / 0 | 1 / 1 / 6 |
| Median idle worker-seconds: control / `rx` / `rxr` | 10.4 / 154.1 / 157.9 | 6.4 / 87.2 / 75.0 |
| Median worker-orders per game: control / `rx` / `rxr` | 8.5 / 71 / 89.5 | 10 / 26 / 31 |
| Most orders for one worker, any game: control / `rx` / `rxr` | 2 / 29 / 44 | 4 / 19 / 17 |
| Income after wave 1, median candidate / control: `rx` | 880 / 985 = **0.893** | 1225 / 1135 = 1.079 |
| Income after wave 2 (30 s window), `rx` | 485 / 447.5 = 1.084 | 840 / 855 = 0.982 |
| Income after wave 1, `rxr` | 885 / 985 = 0.898 | 985 / 1135 = 0.868 |
| Income after wave 2, `rxr` | 527.5 / 447.5 = 1.179 | 617.5 / 855 = 0.722 |
| **Gate, `aggressive_s5_rx`** | **FAIL** (4 of 8; income 0.893 on wave 1) | **FAIL** (1 of 8; income passes) |
| **Gate, `aggressive_s5_rxr`** | **FAIL** (0 of 8) | **FAIL** (1 of 8; income fails both waves) |

What this says. **Deaths:** `rx` cuts worst-wave losses in 15 of 16 games and the loss check passes in all 16 (the control passes 7). The first experiment's candidate made Water worse; this one does not. **The gate's other half is out of reach for any evacuation rule:** "a tower stands near the raided base by 330 s" is identical for the control and `rx` on every seed (Skai games 1, 3, 5, 6; Water game 4), because it depends on the CPU's building, not its workers. As written, the gate asks 6 of 8 and the control already fails that check on 4 and 7 of 8 games; I report the gate as failed and do not change the bar. **Income:** `rx` is at 89.3% on Skai after wave 1 (under the 90% bar by 0.7 points) and at or above the control elsewhere; the Skai medians are made of two groups (games 1, 3, 5 with 1385 against 995, games 0, 2, 4, 6 with 670 to 715 against 965 to 980), so the median is not a stable figure. **Idle:** the money is not the cost, the idle time is: 15 times the control's idle worker-seconds on Skai and 14 times on Water, the "mass idling" the plan warned about. With `rx` a worker flees, finds no safe field and stands; the deaths fall because workers stop working. **`rxr`:** adding the response rule lowers deaths less than `rx` (58 against 23 on Skai), fails the Water loss check twice (6 of 8), has the most oscillation (44 orders for one worker) and the worst income on Water. It is dominated by `rx` here.

### 3. Side effects

**The response suite, default seed 1234, all 10 scenarios** (`dotnet $H --data rts/data --response --profile <id>`)

| Scenario | `aggressive_s5` | `aggressive_s5_rx` | `aggressive_s5_rxr` |
|---|---|---|---|
| roc_rush_skai | PASS (19 AA units) | PASS (17) | PASS (17) |
| roc_rush_water | PASS (2) | **FAIL** (1 AA unit; the check wants 2) | PASS (2) |
| mass_pummeler_skai | FAIL (share gain -0.226) | FAIL (-0.094) | FAIL (-0.154) |
| mass_pummeler_water | FAIL (-0.036) | FAIL (-0.008) | FAIL (-0.020) |
| mass_windrunner_skai | PASS (ratio 1.667) | PASS (1.750) | PASS (1.324) |
| mass_windrunner_water | PASS (1.675) | PASS (2.087) | PASS (1.138) |
| worker_raid_skai | FAIL (worst wave 4, no defence) | FAIL (worst wave 0, no defence) | FAIL (2, no defence) |
| worker_raid_water | PASS (3, defence yes) | PASS (1, defence yes) | **FAIL** (7 lost, no defence) |
| turtle_skai | FAIL (45 supply lost) | FAIL (45) | FAIL (45) |
| turtle_water | PASS (14) | PASS (10) | PASS (10) |
| Total | 6 of 10 | 5 of 10 | 5 of 10 |

Two scenarios flip from pass to fail, one for each candidate (`rx`: roc_rush_water, one anti-air unit short; `rxr`: worker_raid_water); none flips the other way. Metrics move in most scenarios (any change of worker behaviour changes the whole game); only the flips are worth noting. Single seed 1234; not guard-checked.

**Ladder, `prototype_1v1`, 24 games each (`aggressive_s5` as baseline A, candidate B), 12 Skai mirror and 12 Water mirror, seats by the ladder's rule, base seed 4417268905531 (0 of 24 derived seeds collide; checked with the script above)**

```bash
dotnet $H --data rts/data --ladder --profile-a aggressive_s5 --profile-b <aggressive_s5_rx|aggressive_s5_rxr> --games 12 --maps prototype_1v1 --matchups skai_vs_skai,water_vs_water --seed 4417268905531 --jobs <4|3> --out $S/ladder/<profile>
```

| Candidate | Cell | Games | Candidate wins | Median end tick (seconds) |
|---|---|---:|---:|---|
| `aggressive_s5_rx` | Skai mirror | 12 | 6 | 13119 (656 s) |
| | Water mirror | 12 | 3 | 12632 (632 s) |
| | All | 24 | **9** | 12703 (635 s) |
| `aggressive_s5_rxr` | Skai mirror | 12 | 6 | 12803 (640 s) |
| | Water mirror | 12 | 4 | 14483 (724 s) |
| | All | 24 | **10** | 13443.5 (672 s) |

`rx`: `LADDER ... wins=9 fraction=0.375 ... FAIL` against the harness bar of 0.65; effect -12.5 points, interval [-31.3, +9.5], `NO_MEASURABLE_EFFECT` (p = 0.31); the determinism spot check re-ran 2 games with 0 mismatches. `rxr`: 10 wins, fraction 0.417, effect -8.3, interval [-27.9, +13.4], `NO_MEASURABLE_EFFECT` (p = 0.54), spot check 0 mismatches. For comparison, the first experiment's `aggressive_s5_rs` won 1 of 24 and the `use_raid_workers`-only copy 2 of 24 (different base seed). With 24 games and an interval this wide, "no measurable effect" is the honest reading: the candidates are not shown to be equal to the baseline (the interval reaches -31 points) and not shown to be worse.

Orders and idle time per ladder game came cheaply from `--trace` of the same 24 games per candidate (same seeds and seats; 30 s samples, so idle worker-seconds are idle workers at each sample times 30; "gather" and "move" are all gather and move_unit commands of that player, not only evacuations). Medians over the 24 games, candidate / baseline in the same game:

| Candidate | Idle worker-seconds | Gather commands | Move commands |
|---|---|---|---|
| `aggressive_s5_rx` | 585 / 180 | 174 / 69.5 | 391.5 / 322.5 |
| `aggressive_s5_rxr` | 930 / 210 | 214 / 94 | 534 / 354 |

The candidates idle three to four times as long as the baseline in ordinary games and give two to three times the gather commands.

### 4. Earth and Fire scenarios

Not added. `response_worker_raid_earth.json` and `..._fire.json` would be plain copies of the Skai and Water scripts with other unit IDs, but the scenario list lives in `rts/data/scripts/ai_eval/ai_eval.json`, and tests pin its size (`LadderTests` expects 10 response tests, `ResponseGuardTests` 10 guard scenarios). Adding the two would break those tests, which the task said to avoid.

## Tests

Build: `dotnet build rts/RtsGame.sln -c Release`: 0 warnings, 0 errors.

`dotnet test` in two chunks, Release, warnings as errors, 0 warnings: `FullyQualifiedName!~Sim.Tests.Ai` gave Rts.Replay.Tests 33 passed, Rts.Net.Tests 33 passed, Rts.Sim.Tests 1040 passed (34 m 12 s); `FullyQualifiedName~Sim.Tests.Ai` gave 549 passed (1 h 4 m; the first experiment's 539 plus the 10 new tests). 1655 passed, 0 failed.

New: RX-1 two raiders, one exposing the workers and closing field 6, one beside the straight way to the nearest open field 7: the workers do not take field 7, they take field 1; RX-2 raiders cover every served field and the home point and the way home passes both: no field is open and no worker is sent home; RX-3 a worker on open field 7 gets no order while the workers on closed field 6 do; RX-4 with a budget of 1 the worker with a new damage report is ordered first (and without the report the lowest exposed worker is); RX-5 an idle worker beside the base stays while the way to the nearest field crosses a raider's reach, and is sent to a field once no raider is visible; RX-6 one order per worker, a field closes with the sighting and reopens when the raider has gone (read through the economy probe), no raid memory is written; RX-7 parsing (margin 0 to 20, budget 1 to 50, absent keys mean off, `use_raid_workers` with the switch is rejected, `use_raid_response` with it loads); RX-8 (in `AiProductionTests`) `rx` and `rxr` play the same 4000-tick Skai against Water game twice with the same commands, draws and state hash, and `aggressive_s5` with the keys written as off plays the same game as `aggressive_s5`; RX-9 the two profile files differ from `aggressive_s5` only in the listed keys, and no other profile has the switch; RX-10 off (absent, or false with another margin and budget) gives identical intents and raid memory. No existing test or pinned hash was edited; the six profile-list tests and `Off1` only gained the new IDs.

## What was not checked

- Earth and Fire scenarios (see 4).
- Any seed other than the 8 per faction, and the confirmation on a second fresh set that the plan asks for (the gate failed, so it was not run).
- A version in which "stay" is judged by the exposure at the destination of the current order. This is the obvious next change (the traces point at it), but it is a different rule and a third arm.
- Margins other than 4, budgets other than 12, and combinations with the sight warning (`use_raid_sight_warning` needs `use_raid_workers`, which this switch excludes).
- Whether the lost ordinary games in Phase 0 come from fights; no per-fight metric exists and none was added.
- Why the "tower near the raided base" check fails on 4 of 8 Skai and 7 of 8 Water control games; it is unrelated to workers and out of scope for this step (the raid_trace report notes the refusal reasons are not exposed).
- Ladder games on other seats or maps, cross-faction ladder games, the `--paired` ladder.
- The Unity side: the candidates are hidden profiles and are not offered in the menu.

## Recommendation

**Keep `aggressive_s5_rx` as a candidate; do not promote it; drop `aggressive_s5_rxr`.**

- `rx` is the first rule of the three tried in step 2 that removes the deaths (23 and 18 total against 121 and 85) and passes the worker-loss check on every seed, without making the Water scenario worse, and in ordinary games it is not measurably worse than the baseline (9 of 24; the earlier candidates won 1 and 2).
- It does not pass the gate as written, for two reasons that are independent of each other: the tower check is not an evacuation matter, and income after wave 1 on Skai is 0.893. Both bars were left as they were.
- The way it saves workers is by not working: 14 to 15 times the control's idle worker-seconds, three to four times in ordinary games, and workers that cross between bases (up to 29 orders for one worker). That is the plan's "mass idling can look like success" in a milder form. The defect is understood: "stay" ignores where the current order leads. A third arm that fixes it, and the question of what to do with workers that have no safe field (the plan's "all routes dangerous" case), is the next experiment for this step. If that experiment also stalls on idle time, the remaining lever is the defence (a tower or army before the first wave), which is step 3.
- `rxr` adds the response rule's delay to the defence (first defender in range at 147 s against 128 s in the trace), loses more workers than `rx`, fails the Water scenario and has the worst oscillation. Drop it.
